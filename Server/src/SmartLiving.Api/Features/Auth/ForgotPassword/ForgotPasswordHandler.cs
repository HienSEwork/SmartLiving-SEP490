using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Auth;

public sealed record ForgotPasswordRequest(string Email);

public sealed class ForgotPasswordHandler(IUserRepository userRepository, OtpService otp)
{
    public async Task HandleAsync(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        var email = AuthRules.ValidEmail(request.Email);
        var user = await userRepository.GetByEmailAsync(email, cancellationToken);
        if (user is null || !user.IsActive)
        {
            return;     // BR-06: same response whether or not the account exists
        }
        await otp.IssueAndSendIfCooledDownAsync(user, OtpPurpose.PasswordReset, cancellationToken);
    }
}
