using SmartLiving.Api.Common;
using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.Technicians;

/// <summary>FE-14: the email of the technician of an old roster entry (added before invitations worked by email only).</summary>
public sealed record InviteTechnicianRequest(string? Email);

public sealed class InviteTechnicianHandler(TechnicianRosterService roster, TechnicianInviteService invites)
{
    /// <summary>
    /// Invites the technician of an old entry that has no login yet. On acceptance the entry is linked and takes the technician's
    /// own profile, so its task history is kept.
    /// </summary>
    /// <exception cref="BusinessException">
    /// NOT_FOUND outside the owner's roster, TECHNICIAN_INACTIVE, TECHNICIAN_ALREADY_LINKED, and the errors of
    /// <see cref="TechnicianInviteService.InviteAsync"/>.
    /// </exception>
    public async Task<InviteTechnicianResponse> HandleAsync(Actor actor, Guid id, InviteTechnicianRequest request,
        CancellationToken cancellationToken)
    {
        var technician = await roster.GetOwnedAsync(actor, id, cancellationToken);
        if (!technician.IsActive)
        {
            throw new BusinessException(ErrorKind.Conflict, "TECHNICIAN_INACTIVE", "Reactivate the technician before inviting them.");
        }
        if (technician.UserId is not null)
        {
            throw new BusinessException(ErrorKind.Conflict, "TECHNICIAN_ALREADY_LINKED", "This technician already has a SmartLiving account.");
        }
        return await invites.InviteAsync(actor, technician, request.Email, cancellationToken);
    }
}
