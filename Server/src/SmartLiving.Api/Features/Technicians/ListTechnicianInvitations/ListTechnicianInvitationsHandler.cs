using SmartLiving.Api.Common;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Technicians;

public sealed class ListTechnicianInvitationsHandler(ITechnicianInvitationRepository invitationRepository, TimeProvider clock)
{
    /// <summary>
    /// Pending invitations that will add a new technician, newest first; expired ones are kept so the owner can send them again.
    /// An invitation for an old roster entry is shown on that entry instead.
    /// </summary>
    public async Task<IReadOnlyList<OwnerTechnicianInvitationResponse>> HandleAsync(Actor actor, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        return (await invitationRepository.ListPendingForOwnerAsync(actor.UserId, cancellationToken))
            .Select(i => TechnicianInviteService.ToResponse(i, now))
            .ToList();
    }
}
