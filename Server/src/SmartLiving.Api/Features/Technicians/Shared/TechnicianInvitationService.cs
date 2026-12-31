using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Technicians;

/// <summary>Name, phone and specialty of a technician: their own profile, the same in every owner's roster.</summary>
public sealed record TechnicianDetails(string FullName, string Phone, string Specialty);

/// <summary>
/// Reading an invitation (by the emailed link, or by id for a signed-in technician) and putting the login on the owner's roster,
/// shared by the preview, accept and decline use cases. <c>Existing</c> is the old roster entry the invitation was sent for, or
/// null when acceptance creates the entry.
/// </summary>
public sealed class TechnicianInvitationService(
    ITechnicianInvitationRepository invitationRepository,
    ITechnicianRepository technicianRepository,
    IUserRepository userRepository,
    TimeProvider clock)
{
    private const int MaxTokenLength = 200;

    /// <summary>The tracked invitation when the link can still be used: pending and not expired. Otherwise INVITATION_INVALID.</summary>
    /// <exception cref="BusinessException">INVITATION_INVALID.</exception>
    public async Task<(TechnicianInvitation Invitation, Technician? Existing)> GetUsableAsync(string? token,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > MaxTokenLength)
        {
            throw TechnicianRules.InvalidInvitation();
        }
        var invitation = await invitationRepository.GetByTokenHashAsync(InvitationTokens.Hash(token.Trim()), cancellationToken);
        return await UsableAsync(invitation, cancellationToken);
    }

    /// <summary>
    /// The tracked invitation addressed to the signed-in technician's own email, still usable. An invitation sent to someone else
    /// is reported as invalid, the same as a missing one.
    /// </summary>
    /// <exception cref="BusinessException">INVITATION_INVALID.</exception>
    public async Task<(TechnicianInvitation Invitation, Technician? Existing, User User)> GetMineAsync(Actor actor, Guid id,
        CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(actor.UserId, cancellationToken) ?? throw TechnicianRules.InvalidInvitation();
        var invitation = await invitationRepository.GetByIdAsync(id, cancellationToken);
        if (invitation is null || !string.Equals(invitation.Email, user.Email, StringComparison.OrdinalIgnoreCase))
        {
            throw TechnicianRules.InvalidInvitation();
        }
        var (usable, existing) = await UsableAsync(invitation, cancellationToken);
        return (usable, existing, user);
    }

    /// <summary>
    /// The profile of a technician who already has an account: the name and phone of the account, the specialty they already
    /// use for other owners. <paramref name="phone"/> and <paramref name="specialty"/> are asked only when the account has none
    /// yet (for example a login created by an administrator); a missing phone is then saved on the account too.
    /// </summary>
    /// <exception cref="BusinessException">MSG02/MSG03 when a missing value is not given or is invalid.</exception>
    public async Task<TechnicianDetails> ProfileOfAsync(User user, string? phone, string? specialty, CancellationToken cancellationToken)
    {
        var entries = await technicianRepository.ListByUserIdAsync(user.Id, cancellationToken);
        var first = entries.Count > 0 ? entries[0] : null;
        // The account's own name and phone are kept as they are (they follow My profile); only a value the account lacks is checked.
        var number = user.Phone ?? TechnicianRules.ValidatePhone(PersonInfoRules.NormalizePhone(phone) ?? first?.Phone);
        var field = first?.Specialty ?? TechnicianRules.ValidateSpecialty(specialty);
        if (user.Phone is null)
        {
            user.UpdateContact(user.DisplayName, number, clock.GetUtcNow().UtcDateTime);
        }
        return new TechnicianDetails(user.DisplayName, number, field);
    }

    /// <summary>
    /// Puts the login on the owner's roster with the technician's own profile and closes the invitation. A new entry is created,
    /// or the old entry the invitation was sent for is linked and given the profile. The availability is shared by every entry of
    /// the login, so the entry takes the value the technician already uses for other owners.
    /// </summary>
    /// <exception cref="BusinessException">MSG04 when the owner already has this login in their roster.</exception>
    public async Task<Technician> JoinAsync(TechnicianInvitation invitation, Technician? existing, User user, TechnicianDetails profile,
        DateTime now, CancellationToken cancellationToken)
    {
        var entries = await technicianRepository.ListByUserIdAsync(user.Id, cancellationToken);
        if (entries.Any(t => t.OwnerId == invitation.OwnerId && t.Id != existing?.Id))
        {
            throw new BusinessException(ErrorKind.Conflict, "MSG04", TechnicianRules.Msg04, "email");
        }
        var entry = existing;
        if (entry is null)
        {
            entry = new Technician(Guid.NewGuid(), invitation.OwnerId, user.Id, profile.FullName, profile.Phone, profile.Specialty, now);
            await technicianRepository.AddAsync(entry, cancellationToken);
        }
        else
        {
            entry.LinkAccount(user.Id, now);
            entry.UpdateInfo(profile.FullName, profile.Phone, profile.Specialty, now);
        }
        if (entries.FirstOrDefault(t => t.Id != entry.Id) is { } other)
        {
            entry.SetAvailability(other.Availability, now);
        }
        invitation.Accept(user.Id, entry.Id, now);
        return entry;
    }

    private async Task<(TechnicianInvitation Invitation, Technician? Existing)> UsableAsync(TechnicianInvitation? invitation,
        CancellationToken cancellationToken)
    {
        if (invitation is null || !invitation.IsUsable(clock.GetUtcNow().UtcDateTime))
        {
            throw TechnicianRules.InvalidInvitation();
        }
        if (invitation.TechnicianId is not { } technicianId)
        {
            return (invitation, null);
        }
        // An invitation for an old entry is usable only while that entry is active and still has no login.
        var technician = await technicianRepository.GetByIdAsync(technicianId, cancellationToken);
        if (technician is null || !technician.IsActive || technician.UserId is not null)
        {
            throw TechnicianRules.InvalidInvitation();
        }
        return (invitation, technician);
    }
}
