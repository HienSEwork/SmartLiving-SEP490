using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Auth;

public sealed record ForgotPasswordRequest(string Email);

public sealed class ForgotPasswordHandler(IUserRepository userRepository, OtpService otp, AuthAuditService audit, IUnitOfWork unitOfWork)
{
    public async Task<OtpSendResponse> HandleAsync(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        var email = AuthRules.ValidEmail(request.Email);
        // BR-06: the resend cooldown is kept per email address, so an unknown email gets the same answer too.
        var retryAfter = await otp.ClaimRequestSlotAsync(email, OtpPurpose.PasswordReset, cancellationToken);
        if (retryAfter > 0)
        {
            return new OtpSendResponse(retryAfter);
        }

        var user = await userRepository.GetByEmailAsync(email, cancellationToken);
        if (user is null || !user.IsActive)
        {
            return new OtpSendResponse(0);     // BR-06: same response whether or not the account exists
        }
        await otp.IssueAndSendIfCooledDownAsync(user, OtpPurpose.PasswordReset, cancellationToken);
        await audit.RecordAsync(AuthAuditAction.PasswordResetRequested, user.Id, null, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new OtpSendResponse(0);
    }
}
