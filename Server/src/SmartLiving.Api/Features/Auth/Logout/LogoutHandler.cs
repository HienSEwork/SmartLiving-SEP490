using Microsoft.EntityFrameworkCore;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.Auth;

/// <summary>Body of <c>POST /auth/logout</c> for non-browser clients; browser clients send the cookie instead.</summary>
public sealed record LogoutRequest(string? RefreshToken);

public sealed class LogoutHandler(SessionService sessions, AuthAuditService audit, IUnitOfWork unitOfWork, TimeProvider clock)
{
    /// <param name="session">The access token of the request; null when it is missing or expired.</param>
    /// <param name="rawRefreshToken">The refresh token presented by the client, if any.</param>
    /// <param name="cancellationToken">Cancellation of the request.</param>
    public async Task HandleAsync(CurrentSession? session, string? rawRefreshToken, CancellationToken cancellationToken)
    {
        Guid? userId = session?.UserId;
        if (!string.IsNullOrWhiteSpace(rawRefreshToken) && rawRefreshToken.Length <= 128)
        {
            var stored = await sessions.FindRefreshTokenAsync(rawRefreshToken, cancellationToken);
            // A signed-in caller may only end its own session; without an access token, holding the token is the proof.
            if (stored is not null && (session is null || stored.UserId == session.UserId))
            {
                stored.Revoke(clock.GetUtcNow().UtcDateTime);
                userId ??= stored.UserId;
            }
        }
        if (userId is null)
        {
            return;     // nothing to end: logging out twice is harmless
        }
        await audit.RecordAsync(AuthAuditAction.Logout, userId, null, cancellationToken);
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // The token was rotated or revoked at the same moment (another tab, a sign-out-everywhere): already ended.
        }
        if (session is not null)
        {
            await sessions.RevokeAccessTokenAsync(session);
        }
    }
}
