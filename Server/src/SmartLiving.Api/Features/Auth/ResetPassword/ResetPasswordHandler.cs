using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;
using SmartLiving.Infrastructure.Security;

namespace SmartLiving.Api.Features.Auth;

public sealed record ResetPasswordRequest(string Email, string Code, string NewPassword, string ConfirmPassword);

public sealed class ResetPasswordHandler(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    OtpService otp,
    SessionService sessions,
    AuthAuditService audit,
    PasswordNoticeService notice,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    public async Task HandleAsync(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        var email = AuthRules.ValidEmail(request.Email);
        AuthRules.ValidateNewPassword(request.NewPassword, request.ConfirmPassword, "newPassword");
        var user = await userRepository.GetByEmailAsync(email, cancellationToken) ?? throw AuthRules.OtpFailed();
        var code = await otp.CheckAsync(user, OtpPurpose.PasswordReset, request.Code, cancellationToken);

        var now = clock.GetUtcNow().UtcDateTime;
        code.Consume(now);
        user.ChangePasswordHash(passwordHasher.Hash(request.NewPassword), now);
        user.ResetFailedLogins();
        await sessions.EndAllSessionsAsync(user.Id, now);     // including access tokens already issued
        await audit.RecordAsync(AuthAuditAction.PasswordReset, user.Id, "Đã đăng xuất mọi phiên", cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        notice.SendInBackground(user, PasswordNoticeService.Reset, now);
    }
}
