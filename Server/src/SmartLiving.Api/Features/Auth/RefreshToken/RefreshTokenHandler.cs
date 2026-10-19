using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Auth;

public sealed record RefreshTokenRequest(string RefreshToken);

/// <summary>Token rotation with reuse detection.</summary>
public sealed class RefreshTokenHandler(
    IUserRepository userRepository,
    IRefreshTokenRepository refreshTokenRepository,
    SessionService sessions,
    AuthAuditService audit,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    public async Task<LoginResponse> HandleAsync(RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            throw InvalidRefreshToken();
        }
        var now = clock.GetUtcNow().UtcDateTime;
        var stored = await sessions.FindRefreshTokenAsync(request.RefreshToken, cancellationToken)
                     ?? throw InvalidRefreshToken();

        if (!stored.IsActive(now))
        {
            if (stored.ReplacedByTokenId is not null)
            {
                // A rotated token was presented again: treat as theft and end every session of the user.
                await sessions.RevokeAllRefreshTokensAsync(stored.UserId, now, cancellationToken);
                await audit.RecordAsync(AuthAuditAction.TokenReuseDetected, stored.UserId, "Every session was signed out", cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            throw InvalidRefreshToken();
        }

        var user = await userRepository.GetByIdAsync(stored.UserId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            stored.Revoke(now);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            throw InvalidRefreshToken();
        }

        var (raw, next) = sessions.NewRefreshToken(user.Id, now);
        stored.Revoke(now, next.Id);
        await refreshTokenRepository.AddAsync(next, cancellationToken);
        await audit.RecordAsync(AuthAuditAction.TokenRefresh, user.Id, null, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return sessions.ToResponse(user, raw, next);
    }

    private static BusinessException InvalidRefreshToken() =>
        new(ErrorKind.Unauthorized, "INVALID_REFRESH_TOKEN", "Your session has expired. Please log in again.");
}
