using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Auth;

public sealed record VerifyResetOtpRequest(string Email, string Code);

public sealed class VerifyResetOtpHandler(IUserRepository userRepository, OtpService otp)
{
    public async Task HandleAsync(VerifyResetOtpRequest request, CancellationToken cancellationToken)
    {
        var email = AuthRules.ValidEmail(request.Email);
        var user = await userRepository.GetByEmailAsync(email, cancellationToken) ?? throw AuthRules.OtpFailed();
        // Checked but not consumed: the same code authorises the reset on the next screen.
        await otp.CheckAsync(user, OtpPurpose.PasswordReset, request.Code, cancellationToken);
    }
}
