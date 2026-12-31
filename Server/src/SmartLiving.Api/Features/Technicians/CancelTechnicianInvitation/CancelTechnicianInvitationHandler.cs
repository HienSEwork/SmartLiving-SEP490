using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Technicians;

public sealed class CancelTechnicianInvitationHandler(
    ITechnicianInvitationRepository invitationRepository,
    TechnicianAuditService audit,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    /// <summary>Same audit action as withdrawing the invitation of an old roster entry.</summary>
    public const string RevokedAction = "TECHNICIAN_INVITATION_REVOKED";

    /// <exception cref="BusinessException">NOT_FOUND when the invitation is not the owner's or is no longer pending.</exception>
    public async Task HandleAsync(Actor actor, Guid invitationId, CancellationToken cancellationToken)
    {
        var invitation = await invitationRepository.GetByIdAsync(invitationId, cancellationToken);
        if (invitation is null || invitation.OwnerId != actor.UserId || invitation.Status != InvitationStatus.Pending)
        {
            throw BusinessException.NotFound("invitation");
        }
        invitation.Revoke(clock.GetUtcNow().UtcDateTime);
        await audit.RecordInvitationAsync(RevokedAction, invitation, actor.UserId, invitation.Email, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
