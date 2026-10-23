using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Technicians;

public sealed class ChangeTechnicianStatusHandler(
    ITechnicianRepository technicianRepository,
    IMaintenanceAssignmentRepository assignmentRepository,
    TechnicianRosterService roster,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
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
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await roster.GetDetailAsync(actor, id, cancellationToken);
    }
}
