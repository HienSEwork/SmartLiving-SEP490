using System.Globalization;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;

namespace SmartLiving.Infrastructure.Security;

/// <summary>Deny-list of access tokens revoked before they expire.</summary>
public interface ITokenRevocationStore
{
    /// <summary>Denies one access token (logout, the token used to change the password).</summary>
    Task RevokeAsync(string tokenId, DateTime expiresAt, CancellationToken cancellationToken);

    /// <summary>
    /// Denies every access token of the user issued before now (password change or reset, account lock, role change,
    /// refresh-token theft). Tokens issued afterwards stay valid.
    /// </summary>
    Task RevokeAllForUserAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>True when the token itself was revoked or was issued before its user was signed out everywhere.</summary>
    Task<bool> IsRevokedAsync(string tokenId, Guid userId, DateTime issuedAt, CancellationToken cancellationToken);
}

/// <summary>
/// Access-token deny-list kept in the distributed cache (Redis in Docker / production, memory in local development).
/// Entries live only until the tokens they deny would have expired anyway.
/// </summary>
public sealed partial class DistributedCacheTokenRevocationStore(
    IDistributedCache cache,
    JwtOptions jwt,
    TimeProvider clock,
    ILogger<DistributedCacheTokenRevocationStore> logger) : ITokenRevocationStore
{
    private static string TokenKey(string tokenId) => $"auth:revoked:{tokenId}";

    private static string UserKey(Guid userId) => $"auth:revoked-user:{userId:N}";

    public async Task RevokeAsync(string tokenId, DateTime expiresAt, CancellationToken cancellationToken)
    {
        var ttl = expiresAt - clock.GetUtcNow().UtcDateTime;
        if (ttl <= TimeSpan.Zero)
        {
            return;
        }
        await TrySetAsync(TokenKey(tokenId), "1", ttl, cancellationToken);
    }

    public Task RevokeAllForUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        // Second precision like the token's iat claim: tokens issued strictly before this second are refused.
        var revokedAt = clock.GetUtcNow().ToUnixTimeSeconds();
        // Every token issued before now has expired once a full access-token lifetime (plus clock skew) has passed.
        var ttl = TimeSpan.FromMinutes(jwt.AccessTokenMinutes) + TimeSpan.FromMinutes(1);
        return TrySetAsync(UserKey(userId), revokedAt.ToString(CultureInfo.InvariantCulture), ttl, cancellationToken);
    }

    public async Task<bool> IsRevokedAsync(string tokenId, Guid userId, DateTime issuedAt, CancellationToken cancellationToken)
    {
        try
        {
            if (await cache.GetStringAsync(TokenKey(tokenId), cancellationToken) is not null)
            {
                return true;
            }
            var userRevokedAt = await cache.GetStringAsync(UserKey(userId), cancellationToken);
            return userRevokedAt is not null
                   && long.TryParse(userRevokedAt, NumberStyles.Integer, CultureInfo.InvariantCulture, out var revokedAt)
                   && new DateTimeOffset(DateTime.SpecifyKind(issuedAt, DateTimeKind.Utc)).ToUnixTimeSeconds() < revokedAt;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Fail open: a cache outage must not lock every user out. Refresh tokens are revoked in the database, so
            // a denied session ends at the latest when its access token expires (Jwt:AccessTokenMinutes).
            LogCacheFailure(logger, exception, "check");
            return false;
        }
    }

    private async Task TrySetAsync(string key, string value, TimeSpan ttl, CancellationToken cancellationToken)
    {
        try
        {
            await cache.SetStringAsync(key, value,
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = ttl }, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Refresh tokens are already revoked in the database; the access token simply lives until expiry.
            LogCacheFailure(logger, exception, "revoke");
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Token revocation cache unavailable during {Operation}.")]
    private static partial void LogCacheFailure(ILogger logger, Exception exception, string operation);
}
