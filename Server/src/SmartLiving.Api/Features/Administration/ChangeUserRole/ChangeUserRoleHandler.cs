using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.Administration;

/// <summary>
/// UC-94 Manage Roles (Sprint 2 scope): move an account between the five built-in roles. The account is signed out
/// everywhere because its tokens carry the old role.
/// </summary>
public sealed class ChangeUserRoleHandler(UserAccountAdminService admin)
{
    public static readonly IReadOnlySet<string> BuiltInRoles = new HashSet<string>
    {
        UserRoles.Resident, UserRoles.Owner, UserRoles.Technician, UserRoles.Provider, UserRoles.Admin,
    };

    public async Task<UserAdminResponse> HandleAsync(Guid id, ChangeUserRoleRequest request, Guid actorId, CancellationToken cancellationToken)
    {
        var role = request.Role?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(role) || !BuiltInRoles.Contains(role))
        {
            throw new BusinessException(ErrorKind.Validation, "MSG03",
                "Vai trò phải là RESIDENT, OWNER, TECHNICIAN, PROVIDER hoặc ADMIN.", "role");
        }

        var user = await admin.GetUserAsync(id, cancellationToken);
        if (user.Role == role)
        {
            throw new BusinessException(ErrorKind.Conflict, "ROLE_UNCHANGED", "Tài khoản đã có vai trò này.", "role");
        }
        if (role != UserRoles.Admin)
        {
            await admin.EnsureNotLastActiveAdminAsync(user, "Không thể đổi vai trò của quản trị viên đang hoạt động cuối cùng.", cancellationToken);
        }
        await admin.EnsureNoLiveDataAsync(user, cancellationToken);

        var previous = user.Role;
        user.ChangeRole(role, admin.Now);
        await admin.SignOutEverywhereAsync(user.Id, cancellationToken);
        await admin.SaveWithAuditAsync(AdminAuditAction.UserRoleChanged, actorId, user, $"{previous} -> {role}", cancellationToken);
        return UserAdminResponse.From(user);
    }
}
