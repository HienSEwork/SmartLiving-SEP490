using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.Administration;

/// <summary>UC-93 Lock User Account: a locked account cannot log in and is signed out of every device.</summary>
public sealed class LockUserHandler(UserAccountAdminService admin)
{
    public const int MaxReasonLength = 300;

    public async Task<UserAdminResponse> HandleAsync(Guid id, LockUserRequest request, Guid actorId, CancellationToken cancellationToken)
    {
        var reason = request.Reason?.Trim();
        if (string.IsNullOrEmpty(reason))
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", "Vui lòng nhập lý do khoá tài khoản.", "reason");
        }
        if (reason.Length > MaxReasonLength)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG03", $"Lý do khoá tối đa {MaxReasonLength} ký tự.", "reason");
        }

        var user = await admin.GetUserAsync(id, cancellationToken);
        if (user.Status == UserStatus.Locked)
        {
            throw new BusinessException(ErrorKind.Conflict, "USER_ALREADY_LOCKED", "Tài khoản này đã bị khoá.");
        }
        await admin.EnsureNotLastActiveAdminAsync(user, "Không thể khoá tài khoản quản trị viên đang hoạt động cuối cùng.", cancellationToken);

        user.Lock(reason, admin.Now);
        await admin.SignOutEverywhereAsync(user.Id, cancellationToken);
        await admin.SaveWithAuditAsync(AdminAuditAction.UserLocked, actorId, user, reason, cancellationToken);
        return UserAdminResponse.From(user);
    }
}
