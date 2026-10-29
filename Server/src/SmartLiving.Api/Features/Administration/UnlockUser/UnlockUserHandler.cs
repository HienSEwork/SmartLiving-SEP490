using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.Administration;

/// <summary>UC-93 Unlock User Account: login is restored; an account that never verified its email stays unverified.</summary>
public sealed class UnlockUserHandler(UserAccountAdminService admin)
{
    public async Task<UserAdminResponse> HandleAsync(Guid id, Guid actorId, CancellationToken cancellationToken)
    {
        var user = await admin.GetUserAsync(id, cancellationToken);
        if (user.Status != UserStatus.Locked)
        {
            throw new BusinessException(ErrorKind.Conflict, "USER_NOT_LOCKED", "Tài khoản này không bị khoá.");
        }

        user.Unlock(admin.Now);
        await admin.SaveWithAuditAsync(AdminAuditAction.UserUnlocked, actorId, user, null, cancellationToken);
        return UserAdminResponse.From(user);
    }
}
