using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Technicians;

public sealed class ChangeTechnicianStatusHandler(
    ITechnicianRepository technicianRepository,
    IMaintenanceAssignmentRepository assignmentRepository,
    ITechnicianInvitationRepository invitationRepository,
    IAuditLogRepository auditLogRepository,
    TechnicianRosterService roster,
    IUnitOfWork unitOfWork,
    IHttpContextAccessor httpContextAccessor,
    TimeProvider clock)
{
    /// <summary>Audit actions of UC-69 (BR-44).</summary>
    public const string DeactivatedAction = "TECHNICIAN_DEACTIVATED";
    public const string ReactivatedAction = "TECHNICIAN_REACTIVATED";
    private const int MaxCorrelationIdLength = 64;

    /// <exception cref="BusinessException">
    /// MSG02/MSG03 invalid input, NOT_FOUND outside the owner's roster, INVALID_STATUS when unchanged,
    /// TECHNICIAN_HAS_OPEN_TASKS (BR-32), MSG04 duplicate phone on reactivation.
    /// </exception>
    public async Task<TechnicianDetailResponse> HandleAsync(Actor actor, Guid id, ChangeTechnicianStatusRequest request,
        CancellationToken cancellationToken)
    {
        var status = TechnicianRules.OneOf(request.Status, [ActiveStatus.Active, ActiveStatus.Inactive], "status")
                     ?? throw new BusinessException(ErrorKind.Validation, "MSG02", TechnicianRules.Msg02("status"), "status");
        var technician = await roster.GetOwnedAsync(actor, id, cancellationToken);
        if (technician.Status == status)
        {
            throw new BusinessException(ErrorKind.Conflict, "INVALID_STATUS", $"Kỹ thuật viên đã ở trạng thái {status}.", "status");
        }

        var now = clock.GetUtcNow().UtcDateTime;
        if (status == ActiveStatus.Inactive)
        {
            // BR-32: work in progress must be completed, reassigned or cancelled first.
            if (await assignmentRepository.AnyAsync(a => a.TechnicianId == id && a.Status == AssignmentStatus.Active, cancellationToken))
            {
                throw new BusinessException(ErrorKind.Conflict, "TECHNICIAN_HAS_OPEN_TASKS",
                    "Kỹ thuật viên vẫn còn việc chưa hoàn thành. Hãy chuyển hoặc huỷ các việc đó trước.");
            }
            technician.Deactivate(now);
            // A deactivated technician must not be able to create a login from an earlier invitation.
            (await invitationRepository.GetPendingForTechnicianAsync(id, cancellationToken))?.Revoke(now);
        }
        else
        {
            // Eligibility is restored only after the owner has reviewed the contact and the specialty.
            if (string.IsNullOrWhiteSpace(request.Phone))
            {
                throw new BusinessException(ErrorKind.Validation, "MSG02", TechnicianRules.Msg02("phone"), "phone");
            }
            if (string.IsNullOrWhiteSpace(request.Specialty))
            {
                throw new BusinessException(ErrorKind.Validation, "MSG02", TechnicianRules.Msg02("specialty"), "specialty");
            }
            var (fullName, phone, specialty) = TechnicianRules.ValidateInfo(technician.FullName, request.Phone, request.Specialty);
            if (await technicianRepository.PhoneExistsAsync(actor.UserId, phone, technician.Id, cancellationToken))
            {
                throw TechnicianRules.DuplicatePhone();
            }
            technician.UpdateInfo(fullName, phone, specialty, now);
            technician.Activate(now);
        }

        // UC-69 AC-01: the status change is written to the audit log and committed together with it.
        var http = httpContextAccessor.HttpContext;
        var correlationId = http?.TraceIdentifier is { Length: > MaxCorrelationIdLength } trace ? trace[..MaxCorrelationIdLength] : http?.TraceIdentifier;
        await auditLogRepository.AddAsync(new AuditLog(Guid.NewGuid(), actor.UserId,
            status == ActiveStatus.Inactive ? DeactivatedAction : ReactivatedAction, nameof(Technician), technician.Id.ToString(),
            $"{technician.FullName} ({technician.Phone}, {technician.Specialty})", http?.Connection.RemoteIpAddress?.ToString(),
            correlationId, now), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await roster.GetDetailAsync(actor, id, cancellationToken);
    }
}
