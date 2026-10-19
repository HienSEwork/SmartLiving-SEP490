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

        var normalized = User.NormalizeEmail(email);
        var user = await userRepository.GetByEmailAsync(normalized, cancellationToken);
        if (user is null)
        {
            passwordHasher.Verify(password, _dummyHash.Value);
            await RecordFailureAsync(null, $"Unknown email {normalized}", cancellationToken);
            throw new BusinessException(ErrorKind.Unauthorized, "MSG07", AuthRules.Msg07);
        }
        var now = clock.GetUtcNow().UtcDateTime;
        if (user.IsTemporarilyLocked(now))
        {
            // Not even the password is checked, so guessing cannot continue during the lockout.
            await RecordFailureAsync(user.Id, "Attempt during temporary lockout", cancellationToken);
            throw TemporarilyLocked(user, now);
        }
        if (!passwordHasher.Verify(password, user.PasswordHash))
        {
            user.RegisterFailedLogin(now, options.MaxFailedLoginAttempts, options.LoginLockoutDuration);
            await audit.RecordAsync(AuthAuditAction.LoginFailed, user.Id,
                $"Wrong password ({user.FailedLoginAttempts} in a row)", cancellationToken);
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
                    "Your email has not been verified. Please enter the OTP sent to your email.");
            default:                        // UC-02 A2
                throw new BusinessException(ErrorKind.Forbidden, "ACCOUNT_LOCKED",
                    "Your account is locked. Please contact the administrator.");
        }
    }

    private static BusinessException TemporarilyLocked(User user, DateTime now)
    {
        var minutes = Math.Max(1, (int)Math.Ceiling((user.LockoutEndsAt!.Value - now).TotalMinutes));
        return new BusinessException(ErrorKind.Forbidden, "ACCOUNT_TEMPORARILY_LOCKED",
            $"Too many failed attempts. Please try again in {minutes} minute(s) or reset your password.");
    }
}
