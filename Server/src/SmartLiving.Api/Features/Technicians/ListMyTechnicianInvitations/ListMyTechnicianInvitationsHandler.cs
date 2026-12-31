using SmartLiving.Api.Common;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Technicians;

/// <summary>An invitation waiting for the signed-in technician: which owner invites them, and until when.</summary>
public sealed record MyTechnicianInvitationResponse(Guid Id, string OwnerName, DateTime CreatedAt, DateTime ExpiresAt);

public sealed class ListMyTechnicianInvitationsHandler(
    ITechnicianInvitationRepository invitationRepository,
    ITechnicianRepository technicianRepository,
    IUserRepository userRepository,
    TimeProvider clock)
{
    /// <summary>
    /// Pending, unexpired invitations sent to the technician's own email. An invitation for an old roster entry is left out once
    /// that entry is inactive or already has a login.
    /// </summary>
    public async Task<IReadOnlyList<MyTechnicianInvitationResponse>> HandleAsync(Actor actor, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(actor.UserId, cancellationToken);
        if (user is null)
        {
            return [];
        }
        var pending = await invitationRepository.ListPendingForEmailAsync(user.Email, clock.GetUtcNow().UtcDateTime, cancellationToken);
        var result = new List<MyTechnicianInvitationResponse>(pending.Count);
        foreach (var invitation in pending)
        {
            if (invitation.TechnicianId is { } technicianId
                && await technicianRepository.GetByIdAsync(technicianId, cancellationToken) is not { IsActive: true, UserId: null })
            {
                continue;
            }
            var owner = await userRepository.GetByIdAsync(invitation.OwnerId, cancellationToken);
            result.Add(new MyTechnicianInvitationResponse(invitation.Id, owner?.DisplayName ?? "Chủ nhà", invitation.CreatedAt,
                invitation.ExpiresAt));
        }
        return result;
    }
}
