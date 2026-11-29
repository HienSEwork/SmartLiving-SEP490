using System.Security.Cryptography;
using SmartLiving.Domain.Entities;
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
    IAuditLogRepository auditLogs,
    IEmailSender emailSender,
    EmailOptions emailOptions,
    IHttpContextAccessor httpContextAccessor,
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

        var http = httpContextAccessor.HttpContext;
        var traceId = http?.TraceIdentifier;
        await auditLogs.AddAsync(new AuditLog(Guid.NewGuid(), ownerId, CreatedAction, nameof(User), user.Id.ToString(),
            $"Chủ trọ tạo tài khoản cho cư dân {resident.FullName}", http?.Connection.RemoteIpAddress?.ToString(),
            traceId is { Length: > 64 } ? traceId[..64] : traceId, now), cancellationToken);
        return new IssuedAccountResponse(user.Email, password, EmailSent: false);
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
