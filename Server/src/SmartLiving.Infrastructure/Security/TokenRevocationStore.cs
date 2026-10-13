using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;

namespace SmartLiving.Infrastructure.Security;

/// <summary>Deny-list of access tokens revoked before they expire (logout, password change).</summary>
public interface ITokenRevocationStore
{
    Task RevokeAsync(string tokenId, DateTime expiresAt, CancellationToken cancellationToken);
    Task<bool> IsRevokedAsync(string tokenId, CancellationToken cancellationToken);
}

/// <summary>
/// Access-token deny-list kept in the distributed cache (Redis in Docker, memory in local development).
/// Entries live only until the token would have expired anyway.
/// </summary>
public sealed partial class DistributedCacheTokenRevocationStore(
    IDistributedCache cache,
    TimeProvider clock,
    ILogger<DistributedCacheTokenRevocationStore> logger) : ITokenRevocationStore
{
    private static string Key(string tokenId) => $"auth:revoked:{tokenId}";

    public async Task RevokeAsync(string tokenId, DateTime expiresAt, CancellationToken cancellationToken)
    {
        var ttl = expiresAt - clock.GetUtcNow().UtcDateTime;
        if (ttl <= TimeSpan.Zero)
        {
            return;
        }
        try
        {
            await cache.SetStringAsync(Key(tokenId), "1",
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = ttl }, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Refresh tokens are already revoked in the database; the access token simply lives until expiry.
            LogCacheFailure(logger, exception, "revoke");
        }
    }

    public async Task<bool> IsRevokedAsync(string tokenId, CancellationToken cancellationToken)
    {
        try
        {
            return await cache.GetStringAsync(Key(tokenId), cancellationToken) is not null;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Fail open: a cache outage must not lock every user out. Tokens are short-lived (Jwt:AccessTokenMinutes).
            LogCacheFailure(logger, exception, "check");
            return false;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Token revocation cache unavailable during {Operation}.")]
    private static partial void LogCacheFailure(ILogger logger, Exception exception, string operation);
}
