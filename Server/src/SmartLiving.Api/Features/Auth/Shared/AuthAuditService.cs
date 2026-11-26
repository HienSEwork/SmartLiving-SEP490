using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Auth;

/// <summary>Security events of FE-01 written to the audit log (BR-44).</summary>
public static class AuthAuditAction
{
    public const string Register = "REGISTER";
    public const string EmailVerified = "EMAIL_VERIFIED";
    public const string Login = "LOGIN";
    public const string LoginFailed = "LOGIN_FAILED";
    public const string AccountTemporarilyLocked = "ACCOUNT_TEMPORARILY_LOCKED";
    public const string TokenRefresh = "TOKEN_REFRESH";
    public const string TokenReuseDetected = "TOKEN_REUSE_DETECTED";
    public const string Logout = "LOGOUT";
    public const string PasswordResetRequested = "PASSWORD_RESET_REQUESTED";
    public const string PasswordReset = "PASSWORD_RESET";
    public const string PasswordChanged = "PASSWORD_CHANGED";
}

/// <summary>
/// Adds an audit entry with the caller's IP address and request id. The entry is saved with the use case's own
/// unit of work, so it is committed together with the change it describes.
/// </summary>
public sealed class AuthAuditService(IAuditLogRepository auditLogs, IHttpContextAccessor httpContextAccessor, TimeProvider clock)
{
    private const int MaxIdLength = 64;

    /// <param name="action">One of <see cref="AuthAuditAction"/>.</param>
    /// <param name="userId">The account concerned; null when the email is unknown.</param>
    /// <param name="detail">Short human-readable context; never a password, token or OTP.</param>
    /// <param name="cancellationToken">Cancellation of the request.</param>
    public Task RecordAsync(string action, Guid? userId, string? detail, CancellationToken cancellationToken)
    {
        var http = httpContextAccessor.HttpContext;
        var entry = new AuditLog(Guid.NewGuid(), userId, action, nameof(User), userId?.ToString() ?? string.Empty,
            Truncate(detail, MaxDetailLength), http?.Connection.RemoteIpAddress?.ToString(), Truncate(http?.TraceIdentifier, MaxIdLength),
            clock.GetUtcNow().UtcDateTime);
        return auditLogs.AddAsync(entry, cancellationToken);
    }

    // The detail can echo caller input (the email of a failed login): bounded so it cannot bloat the audit log.
    private const int MaxDetailLength = 300;

    private static string? Truncate(string? value, int max) => value is { } text && text.Length > max ? text[..max] : value;
}
