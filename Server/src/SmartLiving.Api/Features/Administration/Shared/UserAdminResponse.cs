using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.Administration;

/// <summary>FE-20 read model returned to clients.</summary>
public sealed record UserAdminResponse(Guid Id, string Email, string DisplayName, string? Phone, string Role, string Status,
    DateTime? LastLoginAt, DateTime CreatedAt, DateTime? LockedAt, string? LockReason)
{
    public static UserAdminResponse From(User user) => new(user.Id, user.Email, user.DisplayName, user.Phone, user.Role,
        user.Status, user.LastLoginAt, user.CreatedAt, user.LockedAt, user.LockReason);
}
