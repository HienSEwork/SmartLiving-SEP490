using SmartLiving.Api.Common;
using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.Technicians;

public sealed class AddTechnicianHandler(TechnicianInviteService invites)
{
    /// <summary>
    /// UC-65: the owner enters only the technician's email. A new technician gets a one-time link to enter their name, phone,
    /// specialty and password; a technician who already has an account accepts in the app. The roster entry is created on
    /// acceptance from the technician's own profile, so nobody is put on a roster without agreeing to it.
    /// </summary>
    /// <exception cref="BusinessException">See <see cref="TechnicianInviteService.InviteAsync"/>.</exception>
    public Task<InviteTechnicianResponse> HandleAsync(Actor actor, CreateTechnicianRequest request, CancellationToken cancellationToken) =>
        invites.InviteAsync(actor, null, request.Email, cancellationToken);
}
