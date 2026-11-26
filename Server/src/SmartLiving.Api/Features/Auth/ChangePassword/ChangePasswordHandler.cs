using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;
using SmartLiving.Infrastructure.Security;

namespace SmartLiving.Api.Features.Auth;

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword, string ConfirmPassword);

public sealed class ChangePasswordHandler(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    SessionService sessions,
    AuthAuditService audit,
    PasswordNoticeService notice,
    IUnitOfWork unitOfWork,
    AuthOptions options,
    TimeProvider clock)
{
    public async Task<LoginResponse> HandleAsync(CurrentSession session, ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(session.UserId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            throw AuthRules.SessionInvalid();
        }
        if (string.IsNullOrEmpty(request.CurrentPassword))
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", AuthRules.Msg02("current password"), "currentPassword");
        }
        var now = clock.GetUtcNow().UtcDateTime;
        if (user.IsTemporarilyLocked(now))
        {
            throw AuthRules.TemporarilyLocked(user, now);
        }
        if (request.CurrentPassword.Length > 256 || !passwordHasher.Verify(request.CurrentPassword, user.PasswordHash))
        {
            // Same counter as login: a stolen access token cannot be used to guess the password and take the account over.
            user.RegisterFailedLogin(now, options.MaxFailedLoginAttempts, options.LoginLockoutDuration);
            await audit.RecordAsync(AuthAuditAction.LoginFailed, user.Id,
                $"Sai mật khẩu hiện tại khi đổi mật khẩu ({user.FailedLoginAttempts} lần liên tiếp)", cancellationToken);
            if (user.IsTemporarilyLocked(now))
            {
                await audit.RecordAsync(AuthAuditAction.AccountTemporarilyLocked, user.Id,
                    $"Locked until {user.LockoutEndsAt:O}", cancellationToken);
            }
            await unitOfWork.SaveChangesAsync(cancellationToken);
            throw new BusinessException(ErrorKind.Validation, "INVALID_CURRENT_PASSWORD", "Mật khẩu hiện tại không đúng.", "currentPassword");
        }
        AuthRules.ValidateNewPassword(request.NewPassword, request.ConfirmPassword, "newPassword");
        if (request.NewPassword == request.CurrentPassword)
        {
            throw new BusinessException(ErrorKind.Validation, "PASSWORD_UNCHANGED",
                "Mật khẩu mới phải khác mật khẩu hiện tại.", "newPassword");
        }

        user.ChangePasswordHash(passwordHasher.Hash(request.NewPassword), now);
        user.ResetFailedLogins();
        // Every device, this one included, is signed out; this device then receives a fresh session.
        await sessions.EndAllSessionsAsync(user.Id, now);
        await sessions.RevokeAccessTokenAsync(session);
        await audit.RecordAsync(AuthAuditAction.PasswordChanged, user.Id, "Đã đăng xuất các phiên khác", cancellationToken);
        var fresh = await sessions.IssueAsync(user, cancellationToken);   // saves the new hash with the new session
        notice.SendInBackground(user, PasswordNoticeService.Changed, now);
        return fresh;
    }
}
