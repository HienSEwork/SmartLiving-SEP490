using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Technicians;

/// <summary>The token travels in the body, not in the URL, so it does not end up in access logs.</summary>
public sealed record PreviewTechnicianInvitationRequest(string? Token);

/// <summary>What the public invitation page shows; the email is masked.</summary>
public sealed record TechnicianInvitationPreviewResponse(string TechnicianName, string OwnerName, string Email, DateTime ExpiresAt);

public sealed class PreviewTechnicianInvitationHandler(TechnicianInvitationService invitations, IUserRepository userRepository)
{
    /// <exception cref="BusinessException">INVITATION_INVALID.</exception>
    public async Task<TechnicianInvitationPreviewResponse> HandleAsync(PreviewTechnicianInvitationRequest request,
        CancellationToken cancellationToken)
    {
        var (invitation, technician) = await invitations.GetUsableAsync(request.Token, cancellationToken);
        var owner = await userRepository.GetByIdAsync(technician.OwnerId, cancellationToken);
        return new TechnicianInvitationPreviewResponse(technician.FullName, owner?.DisplayName ?? "Chủ nhà",
            InvitationTokens.MaskEmail(invitation.Email), invitation.ExpiresAt);
    }
}
