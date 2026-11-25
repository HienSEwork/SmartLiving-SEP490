using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;
using SmartLiving.Infrastructure.Security;

namespace SmartLiving.Api.Features.Auth;

public sealed record LoginRequest(string Email, string Password);

public sealed class LoginHandler(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    SessionService sessions,
    AuthAuditService audit,
    IUnitOfWork unitOfWork,
    AuthOptions options,
    TimeProvider clock)
{
    private const int MaxPasswordLength = 256;
    private const int MaxEmailLength = 254;

    // Verified against when the email is unknown so both login failures take the same time.
    private readonly Lazy<string> _dummyHash = new(() => passwordHasher.Hash("timing-equaliser-0"));

    public async Task<LoginResponse> HandleAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var email = AuthRules.Required(request.Email, "email", "email");
        var password = request.Password ?? string.Empty;
        if (password.Length == 0)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", AuthRules.Msg02("password"), "password");
        }
        if (password.Length > MaxPasswordLength || email.Length > MaxEmailLength)
        {
            // No account can have such credentials (BR-03 caps passwords at 128): refuse without hashing huge input.
            throw new BusinessException(ErrorKind.Unauthorized, "MSG07", AuthRules.Msg07);
        }

        var normalized = User.NormalizeEmail(email);
        var user = await userRepository.GetByEmailAsync(normalized, cancellationToken);
        if (user is null)
        {
            passwordHasher.Verify(password, _dummyHash.Value);
            await RecordFailureAsync(null, $"Email không tồn tại: {normalized}", cancellationToken);
            throw new BusinessException(ErrorKind.Unauthorized, "MSG07", AuthRules.Msg07);
        }
        var now = clock.GetUtcNow().UtcDateTime;
        if (user.IsTemporarilyLocked(now))
        {
            // Not even the password is checked, so guessing cannot continue during the lockout.
            await RecordFailureAsync(user.Id, "Đăng nhập trong thời gian tạm khoá", cancellationToken);
            throw AuthRules.TemporarilyLocked(user, now);
        }
        if (!passwordHasher.Verify(password, user.PasswordHash))
        {
            user.RegisterFailedLogin(now, options.MaxFailedLoginAttempts, options.LoginLockoutDuration);
            await audit.RecordAsync(AuthAuditAction.LoginFailed, user.Id,
                $"Sai mật khẩu ({user.FailedLoginAttempts} lần liên tiếp)", cancellationToken);
            if (user.IsTemporarilyLocked(now))
            {
                await audit.RecordAsync(AuthAuditAction.AccountTemporarilyLocked, user.Id,
                    $"Locked until {user.LockoutEndsAt:O}", cancellationToken);
            }
            await unitOfWork.SaveChangesAsync(cancellationToken);
            throw new BusinessException(ErrorKind.Unauthorized, "MSG07", AuthRules.Msg07);
        }
        if (user.Status != UserStatus.Active)
        {
            await RecordFailureAsync(user.Id, $"Account {user.Status}", cancellationToken);
        }
        EnsureCanSignIn(user);
        user.RecordLogin(now);
        await audit.RecordAsync(AuthAuditAction.Login, user.Id, null, cancellationToken);
        return await sessions.IssueAsync(user, cancellationToken);
    }

    private async Task RecordFailureAsync(Guid? userId, string detail, CancellationToken cancellationToken)
    {
        await audit.RecordAsync(AuthAuditAction.LoginFailed, userId, detail, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static void EnsureCanSignIn(User user)
    {
        switch (user.Status)
        {
            case UserStatus.Active:
                return;
            case UserStatus.Unverified:     // UC-02 A3: client redirects to Verify Email
                throw new BusinessException(ErrorKind.Forbidden, "EMAIL_NOT_VERIFIED",
                    "Email chưa được xác thực. Vui lòng nhập mã OTP đã gửi tới email.");
            default:                        // UC-02 A2
                throw new BusinessException(ErrorKind.Forbidden, "ACCOUNT_LOCKED",
                    "Tài khoản đã bị khoá. Vui lòng liên hệ quản trị viên.");
        }
    }
}
