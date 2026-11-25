using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Auth;

/// <summary>Body of <c>POST /auth/refresh</c> for non-browser clients; browser clients send the cookie instead.</summary>
public sealed record RefreshTokenRequest(string? RefreshToken);

/// <summary>Token rotation with reuse detection.</summary>
public sealed class RefreshTokenHandler(
    IUserRepository userRepository,
    IRefreshTokenRepository refreshTokenRepository,
    SessionService sessions,
    AuthAuditService audit,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    public async Task<LoginResponse> HandleAsync(string? rawRefreshToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(rawRefreshToken) || rawRefreshToken.Length > 128)
        {
            throw InvalidRefreshToken();
        }
        var now = clock.GetUtcNow().UtcDateTime;
        var stored = await sessions.FindRefreshTokenAsync(rawRefreshToken, cancellationToken)
                     ?? throw InvalidRefreshToken();

        if (!stored.IsActive(now))
        {
            if (stored.ReplacedByTokenId is not null)
            {
                // A rotated token was presented again: one of the two holders is a thief. End every session of the
                // user, including the access tokens already issued, and make them sign in again.
                await sessions.EndAllSessionsAsync(stored.UserId, now);
                await audit.RecordAsync(AuthAuditAction.TokenReuseDetected, stored.UserId, "Đã đăng xuất mọi phiên", cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            throw InvalidRefreshToken();
        }

        var user = await userRepository.GetByIdAsync(stored.UserId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            stored.Revoke(now);
            await SaveRotationAsync(cancellationToken);
            throw InvalidRefreshToken();
        }

        var (raw, next) = sessions.NewRefreshToken(user.Id, now);
        stored.Revoke(now, next.Id);
        await refreshTokenRepository.AddAsync(next, cancellationToken);
        await audit.RecordAsync(AuthAuditAction.TokenRefresh, user.Id, null, cancellationToken);
        await SaveRotationAsync(cancellationToken);
        return sessions.ToResponse(user, raw, next);
    }

    /// <summary>
    /// The old token is revoked only while it is still unrevoked (concurrency token on RevokedAt): when two requests
    /// rotate the same token at once, or a sign-out-everywhere revoked it meanwhile, this one is refused.
    /// </summary>
    private async Task SaveRotationAsync(CancellationToken cancellationToken)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw InvalidRefreshToken();
        }
    }

    private static BusinessException InvalidRefreshToken() =>
        new(ErrorKind.Unauthorized, "INVALID_REFRESH_TOKEN", "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.");
}
