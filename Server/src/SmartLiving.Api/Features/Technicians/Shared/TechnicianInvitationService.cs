using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Technicians;

/// <summary>Reading an invitation link, shared by the public preview and accept use cases.</summary>
public sealed class TechnicianInvitationService(
    ITechnicianInvitationRepository invitationRepository, ITechnicianRepository technicianRepository, TimeProvider clock)
{
    private const int MaxTokenLength = 200;

    /// <summary>
    /// The tracked invitation and its technician when the link can still be used: pending, not expired, and the technician is
    /// active without a login. Otherwise INVITATION_INVALID.
    /// </summary>
    /// <exception cref="BusinessException">INVITATION_INVALID.</exception>
    public async Task<(TechnicianInvitation Invitation, Technician Technician)> GetUsableAsync(string? token,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > MaxTokenLength)
        {
            throw TechnicianRules.InvalidInvitation();
        }
        var invitation = await invitationRepository.GetByTokenHashAsync(InvitationTokens.Hash(token.Trim()), cancellationToken);
        if (invitation is null || !invitation.IsUsable(clock.GetUtcNow().UtcDateTime))
        {
            throw TechnicianRules.InvalidInvitation();
        }
        var technician = await technicianRepository.GetByIdAsync(invitation.TechnicianId, cancellationToken);
        if (technician is null || !technician.IsActive || technician.UserId is not null)
        {
            throw TechnicianRules.InvalidInvitation();
        }
        return (invitation, technician);
    }
}
