using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Technicians;

/// <summary>The token travels in the body, not in the URL, so it does not end up in access logs.</summary>
public sealed record PreviewTechnicianInvitationRequest(string? Token);

/// <summary>
/// What the public invitation page shows; the email is masked. For an old roster entry the name, phone and specialty the owner
/// had entered are given to fill the form in; for a new technician they are null.
/// </summary>
public sealed record TechnicianInvitationPreviewResponse(
    string? TechnicianName, string OwnerName, string Email, DateTime ExpiresAt, string? Phone = null, string? Specialty = null);

public sealed class PreviewTechnicianInvitationHandler(TechnicianInvitationService invitations, IUserRepository userRepository)
{
    /// <exception cref="BusinessException">INVITATION_INVALID.</exception>
    public async Task<TechnicianInvitationPreviewResponse> HandleAsync(PreviewTechnicianInvitationRequest request,
        CancellationToken cancellationToken)
    {
        var (invitation, existing) = await invitations.GetUsableAsync(request.Token, cancellationToken);
        var owner = await userRepository.GetByIdAsync(invitation.OwnerId, cancellationToken);
        return new TechnicianInvitationPreviewResponse(existing?.FullName, owner?.DisplayName ?? "Chủ nhà",
            InvitationTokens.MaskEmail(invitation.Email), invitation.ExpiresAt, existing?.Phone, existing?.Specialty);
    }
}
