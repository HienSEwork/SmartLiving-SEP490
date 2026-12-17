using System.Security.Cryptography;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Email;
using SmartLiving.Infrastructure.Repositories;
using SmartLiving.Infrastructure.Security;

namespace SmartLiving.Api.Features.Residents;

/// <summary>
/// UC-21 / UC-23: an owner who adds a resident gets them an account that works at once. The temporary password is
/// returned to the owner one time only (only its hash is stored) and has to be replaced at the first sign-in; the mailbox
/// is told about the new account. An email that already has an account is never touched here: its holder is asked to
/// accept the link instead (<see cref="ResidentService.RequestAccountLinkAsync"/>).
/// </summary>
public sealed partial class ResidentAccountService(
    IUserRepository users,
    IPasswordHasher passwordHasher,
    IRefreshTokenRepository refreshTokens,
    ITokenRevocationStore revokedAccessTokens,
    AuditTrail audit,
    IEmailSender emailSender,
    EmailOptions emailOptions,
    ILogger<ResidentAccountService> logger,
    TimeProvider clock)
{
    public const string CreatedAction = "RESIDENT_ACCOUNT_CREATED";
    public const int TemporaryPasswordLength = 10;

    // No look-alikes (0/O, 1/l/I): the owner reads the password out or writes it down.
    private const string Letters = "abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ";
    private const string Digits = "23456789";

    /// <summary>Queues the account and its link with the caller's unit of work.</summary>
    public async Task<IssuedAccountResponse> CreateForAsync(Resident resident, string email, Guid ownerId, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var password = NewTemporaryPassword();
        var user = new User(Guid.NewGuid(), email, resident.FullName, resident.Phone, UserRoles.Resident,
            passwordHasher.Hash(password), UserStatus.Active, now);
        user.RequirePasswordChange();
        await users.AddAsync(user, cancellationToken);
        resident.LinkCreatedAccount(user.Id, now);

        await audit.AddAsync(CreatedAction, nameof(User), user.Id, $"Chủ trọ tạo tài khoản cho cư dân {resident.FullName}", ownerId, cancellationToken);
        await audit.AddAsync(ResidentHistory.AccountIssued, ResidentHistory.EntityName, resident.Id, user.Email, ownerId, cancellationToken);
        return new IssuedAccountResponse(user.Email, password, EmailSent: false);
    }

    /// <summary>
    /// The temporary password was lost, or the sign-in email was mistyped: a new password is issued (and the email
    /// corrected) while the account still waits for its first sign-in. An account whose holder chose their own password
    /// is theirs: they use "forgot password", the owner cannot take it over.
    /// </summary>
    public async Task<IssuedAccountResponse> ReissueAsync(Resident resident, string? newEmail, Guid ownerId, CancellationToken cancellationToken)
    {
        var user = resident.UserId is { } userId ? await users.GetByIdAsync(userId, cancellationToken) : null;
        if (user is null)
        {
            throw new BusinessException(ErrorKind.Conflict, "RESIDENT_HAS_NO_ACCOUNT", "Cư dân chưa có tài khoản đăng nhập. Hãy sửa hồ sơ và nhập email đăng nhập.");
        }
        if (!user.MustChangePassword)
        {
            throw new BusinessException(ErrorKind.Conflict, "ACCOUNT_ALREADY_IN_USE",
                "Cư dân đã đăng nhập và đặt mật khẩu riêng. Hãy nhờ cư dân dùng chức năng Quên mật khẩu.");
        }
        var email = newEmail ?? user.Email;
        if (email != user.Email && await users.GetByEmailAsync(email, cancellationToken) is not null)
        {
            throw new BusinessException(ErrorKind.Conflict, "MSG04", "Email này đã có tài khoản khác. Hãy nhập email khác.", "email");
        }

        var password = NewTemporaryPassword();
        var detail = email == user.Email ? email : $"{user.Email} → {email}";
        var now = clock.GetUtcNow().UtcDateTime;
        // A new resident gives one email, used both to sign in and as contact: one typing mistake, one correction.
        if (email != user.Email && string.Equals(resident.Email, user.Email, StringComparison.OrdinalIgnoreCase))
        {
            resident.CorrectEmail(email, now);
        }
        user.ReissueTemporaryPassword(email, passwordHasher.Hash(password), now);
        await audit.AddAsync(ResidentHistory.AccountReissued, ResidentHistory.EntityName, resident.Id, detail, ownerId, cancellationToken);
        return new IssuedAccountResponse(user.Email, password, EmailSent: false);
    }

    /// <summary>Whoever signed in with the old temporary password is signed out (called once the new one is saved).</summary>
    public async Task EndSessionsAsync(Resident resident)
    {
        if (resident.UserId is { } userId)
        {
            await refreshTokens.RevokeAllActiveAsync(userId, clock.GetUtcNow().UtcDateTime, CancellationToken.None);
            await revokedAccessTokens.RevokeAllForUserAsync(userId, CancellationToken.None);
        }
    }

    /// <summary>Called once the account is saved: a mail server that fails does not undo it.</summary>
    public async Task<IssuedAccountResponse> NotifyAsync(IssuedAccountResponse account, Resident resident, CancellationToken cancellationToken)
    {
        var owner = await users.GetByIdAsync(resident.OwnerId, cancellationToken);
        try
        {
            await emailSender.SendResidentAccountAsync(account.Email, resident.FullName, owner?.DisplayName ?? "Chủ trọ",
                $"{emailOptions.AppBaseUrl.TrimEnd('/')}/login", cancellationToken);
            return account with { EmailSent = true };
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogEmailFailed(logger, exception, resident.Id);
            return account;
        }
    }

    /// <summary>Random, with at least one letter and one digit (BR-03).</summary>
    private static string NewTemporaryPassword()
    {
        while (true)
        {
            var password = RandomNumberGenerator.GetString(Letters + Digits, TemporaryPasswordLength);
            if (password.Any(char.IsLetter) && password.Any(char.IsDigit))
            {
                return password;
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Account notice email for resident {ResidentId} could not be sent; the account was kept.")]
    private static partial void LogEmailFailed(ILogger logger, Exception exception, Guid residentId);
}
