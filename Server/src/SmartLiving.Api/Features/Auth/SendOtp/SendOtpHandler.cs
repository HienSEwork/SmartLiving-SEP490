using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Auth;

public sealed record SendOtpRequest(string Email, string Purpose);

public sealed class SendOtpHandler(IUserRepository userRepository, OtpService otp)
{
    public async Task HandleAsync(SendOtpRequest request, CancellationToken cancellationToken)
    {
        var email = AuthRules.ValidEmail(request.Email);
        var purpose = request.Purpose?.Trim().ToUpperInvariant();
        if (!OtpPurpose.IsValid(purpose))
        {
            throw AuthRules.Invalid("purpose");
        }

        // BR-06: the response never reveals whether the email exists, so every branch returns silently.
        var user = await userRepository.GetByEmailAsync(email, cancellationToken);
        if (user is null
            || (purpose == OtpPurpose.EmailVerification && user.Status != UserStatus.Unverified)
            || (purpose == OtpPurpose.PasswordReset && !user.IsActive))
        {
            return;
        }
        await otp.IssueAndSendIfCooledDownAsync(user, purpose!, cancellationToken);
    }
}
