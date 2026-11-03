using SmartLiving.Api.Common;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Technicians;

public sealed class RevokeTechnicianInvitationHandler(
    ITechnicianInvitationRepository invitationRepository,
    TechnicianRosterService roster,
    TechnicianAuditService audit,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    public const string RevokedAction = "TECHNICIAN_INVITATION_REVOKED";

    /// <exception cref="BusinessException">NOT_FOUND outside the owner's roster or when no invitation is pending.</exception>
    public async Task<TechnicianDetailResponse> HandleAsync(Actor actor, Guid id, CancellationToken cancellationToken)
    {
        var technician = await roster.GetOwnedAsync(actor, id, cancellationToken);
        var invitation = await invitationRepository.GetPendingForTechnicianAsync(id, cancellationToken)
                         ?? throw BusinessException.NotFound("invitation");

        invitation.Revoke(clock.GetUtcNow().UtcDateTime);
        await audit.RecordAsync(RevokedAction, technician, actor.UserId, invitation.Email, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await roster.GetDetailAsync(actor, id, cancellationToken);
    }
}
