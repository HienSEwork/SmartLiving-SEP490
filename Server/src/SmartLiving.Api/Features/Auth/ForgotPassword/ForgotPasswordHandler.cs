using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Auth;

public sealed record ForgotPasswordRequest(string Email);

public sealed class ForgotPasswordHandler(IUserRepository userRepository, OtpService otp, AuthAuditService audit, IUnitOfWork unitOfWork)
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
        await audit.RecordAsync(AuthAuditAction.PasswordResetRequested, user.Id, null, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
