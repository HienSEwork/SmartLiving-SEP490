using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;
using SmartLiving.Infrastructure.Security;

namespace SmartLiving.Api.Features.Auth;

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword, string ConfirmPassword);

public sealed class ChangePasswordHandler(
    IUserRepository userRepository, IPasswordHasher passwordHasher, SessionService sessions, AuthAuditService audit, TimeProvider clock)
{
    public async Task<LoginResponse> HandleAsync(CurrentSession session, ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(session.UserId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            throw AuthRules.SessionInvalid();
        }
        if (string.IsNullOrEmpty(request.CurrentPassword))
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", AuthRules.Msg02("current password"), "currentPassword");
        }
        if (!passwordHasher.Verify(request.CurrentPassword, user.PasswordHash))
        {
            throw new BusinessException(ErrorKind.Validation, "INVALID_CURRENT_PASSWORD", "The current password is incorrect.", "currentPassword");
        }
        AuthRules.ValidateNewPassword(request.NewPassword, request.ConfirmPassword, "newPassword");
        if (request.NewPassword == request.CurrentPassword)
        {
            throw new BusinessException(ErrorKind.Validation, "PASSWORD_UNCHANGED",
                "The new password must be different from the current password.", "newPassword");
        }

        var now = clock.GetUtcNow().UtcDateTime;
        user.ChangePasswordHash(passwordHasher.Hash(request.NewPassword), now);
        // Every other device must sign in again; this device receives a fresh session.
        await sessions.RevokeAllRefreshTokensAsync(user.Id, now, cancellationToken);
        await sessions.RevokeAccessTokenAsync(session, cancellationToken);
        await audit.RecordAsync(AuthAuditAction.PasswordChanged, user.Id, "Other sessions were signed out", cancellationToken);
        return await sessions.IssueAsync(user, cancellationToken);
    }
}
