using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Auth;

public sealed record SendOtpRequest(string Email, string Purpose);

/// <summary>
/// Resend of a verification or password reset code. BR-06: every email gets the same answer, including the resend
/// cooldown left (kept per email address), so the client countdown follows the server without revealing an account.
/// </summary>
public sealed class SendOtpHandler(IUserRepository userRepository, OtpService otp)
{
    public async Task<OtpSendResponse> HandleAsync(SendOtpRequest request, CancellationToken cancellationToken)
    {
        var email = AuthRules.ValidEmail(request.Email);
        var purpose = request.Purpose?.Trim().ToUpperInvariant();
        if (!OtpPurpose.IsValid(purpose))
        {
            throw AuthRules.Invalid("purpose");
        }

        var retryAfter = await otp.ClaimRequestSlotAsync(email, purpose!, cancellationToken);
        if (retryAfter > 0)
        {
            return new OtpSendResponse(retryAfter);
        }
        var user = await userRepository.GetByEmailAsync(email, cancellationToken);
        if (user is null
            || (purpose == OtpPurpose.EmailVerification && user.Status != UserStatus.Unverified)
            || (purpose == OtpPurpose.PasswordReset && !user.IsActive))
        {
            return new OtpSendResponse(0);
        }
        await otp.IssueAndSendIfCooledDownAsync(user, purpose!, cancellationToken);
        return new OtpSendResponse(0);
    }
}
