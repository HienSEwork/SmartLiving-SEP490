using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.Auth;

public sealed record LogoutRequest(string? RefreshToken);

public sealed class LogoutHandler(SessionService sessions, AuthAuditService audit, IUnitOfWork unitOfWork, TimeProvider clock)
{
    public async Task HandleAsync(CurrentSession session, LogoutRequest request, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            var stored = await sessions.FindRefreshTokenAsync(request.RefreshToken, cancellationToken);
            if (stored is not null && stored.UserId == session.UserId)
            {
                stored.Revoke(clock.GetUtcNow().UtcDateTime);
            }
        }
        await audit.RecordAsync(AuthAuditAction.Logout, session.UserId, null, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await sessions.RevokeAccessTokenAsync(session, cancellationToken);
    }
}
