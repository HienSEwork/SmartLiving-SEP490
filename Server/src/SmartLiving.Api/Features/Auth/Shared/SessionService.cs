using System.Security.Cryptography;
using AutoMapper;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;
using SmartLiving.Infrastructure.Security;

namespace SmartLiving.Api.Features.Auth;

/// <summary>Sessions: access token plus rotating refresh token, and their revocation.</summary>
public sealed class SessionService(
    IRefreshTokenRepository refreshTokenRepository,
    ITokenService tokenService,
    ITokenRevocationStore revocationStore,
    IUnitOfWork unitOfWork,
    IMapper mapper,
    AuthOptions options,
    TimeProvider clock)
{
    /// <summary>Saves a new refresh token (and any pending change) and returns the token pair.</summary>
    public async Task<LoginResponse> IssueAsync(User user, CancellationToken cancellationToken)
    {
        var (raw, token) = NewRefreshToken(user.Id, clock.GetUtcNow().UtcDateTime);
        await refreshTokenRepository.AddAsync(token, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ToResponse(user, raw, token);
    }

    public LoginResponse ToResponse(User user, string rawRefreshToken, RefreshToken refreshToken)
    {
        var access = tokenService.CreateAccessToken(user);
        return new LoginResponse(access.Token, access.ExpiresAt, rawRefreshToken, refreshToken.ExpiresAt, ToDto(user));
    }

    /// <summary>A random refresh token; only its SHA-256 hash is stored.</summary>
    public (string Raw, RefreshToken Token) NewRefreshToken(Guid userId, DateTime now)
    {
        var raw = AuthRules.Base64Url(RandomNumberGenerator.GetBytes(48));
        return (raw, new RefreshToken(Guid.NewGuid(), userId, AuthRules.Sha256(raw), now, options.RefreshTokenLifetime));
    }

    public Task<RefreshToken?> FindRefreshTokenAsync(string rawToken, CancellationToken cancellationToken) =>
        refreshTokenRepository.GetByTokenHashAsync(AuthRules.Sha256(rawToken), cancellationToken);

    /// <summary>
    /// Signs the user out everywhere, at once: every refresh token is revoked in the database (written immediately, not
    /// with the unit of work, so a concurrent rotation cannot keep a session alive) and every access token issued so far
    /// is denied. Not cancellable: a security revocation must not stop half-way because the client went away.
    /// </summary>
    public async Task EndAllSessionsAsync(Guid userId, DateTime now)
    {
        await refreshTokenRepository.RevokeAllActiveAsync(userId, now, CancellationToken.None);
        await revocationStore.RevokeAllForUserAsync(userId, CancellationToken.None);
    }

    /// <summary>Denies the access token of this request until it would have expired.</summary>
    public async Task RevokeAccessTokenAsync(CurrentSession session)
    {
        if (session.TokenId is not null && session.TokenExpiresAt is not null)
        {
            await revocationStore.RevokeAsync(session.TokenId, session.TokenExpiresAt.Value, CancellationToken.None);
        }
    }

    public AuthUserDto ToDto(User user) => mapper.Map<AuthUserDto>(user);
}
