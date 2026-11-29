using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;
using SmartLiving.Infrastructure.Security;

namespace SmartLiving.Api.Features.Administration;

/// <summary>Audit actions written by FE-20 account administration (BR-44).</summary>
public static class AdminAuditAction
{
    public const string UserLocked = "USER_LOCKED";
    public const string UserUnlocked = "USER_UNLOCKED";
    public const string UserRoleChanged = "USER_ROLE_CHANGED";
}

/// <summary>
/// Rules shared by the account administration use cases (UC-93, UC-94): load the target account, keep at least one
/// active administrator, sign the account out everywhere, and audit the change in the same unit of work.
/// </summary>
public sealed class UserAccountAdminService(
    SmartLivingDbContext context,
    IUserRepository users,
    IRefreshTokenRepository refreshTokens,
    ITokenRevocationStore revokedAccessTokens,
    IAuditLogRepository auditLogs,
    IUnitOfWork unitOfWork,
    IHttpContextAccessor httpContextAccessor,
    TimeProvider clock)
{
    private const int MaxIdLength = 64;

    public DateTime Now => clock.GetUtcNow().UtcDateTime;

    public async Task<User> GetUserAsync(Guid id, CancellationToken cancellationToken) =>
        await users.GetByIdAsync(id, cancellationToken) ?? throw BusinessException.NotFound("user");

    /// <summary>UC-93 / UC-94: an action may not leave the system without an active administrator.</summary>
    public async Task EnsureNotLastActiveAdminAsync(User user, string message, CancellationToken cancellationToken)
    {
        if (user.Role != UserRoles.Admin || user.Status != UserStatus.Active)
        {
            return;
        }
        var otherActiveAdmins = await context.Set<User>().CountAsync(
            u => u.Id != user.Id && u.Role == UserRoles.Admin && u.Status == UserStatus.Active, cancellationToken);
        if (otherActiveAdmins == 0)
        {
            throw new BusinessException(ErrorKind.Conflict, "LAST_ACTIVE_ADMIN", message);
        }
    }

    /// <summary>
    /// UC-94: an account still responsible for live data keeps its role, otherwise that data is left with nobody able
    /// to manage it (an owner's Mini-Houses and tenants, a technician's open work, a resident's tenancy, a listed
    /// business). The data has to be closed or handed over first.
    /// </summary>
    public async Task EnsureNoLiveDataAsync(User user, CancellationToken cancellationToken)
    {
        var reason = user.Role switch
        {
            UserRoles.Owner when await context.Set<MiniHouse>().AnyAsync(h => h.OwnerId == user.Id && h.Status != ActiveStatus.Inactive, cancellationToken)
                => "Chủ trọ còn nhà trọ chưa ngưng hoạt động. Hãy ngưng hoặc bàn giao nhà trọ trước khi đổi vai trò.",
            UserRoles.Technician when await context.Set<Technician>().AnyAsync(t => t.UserId == user.Id && t.Status == ActiveStatus.Active, cancellationToken)
                => "Kỹ thuật viên còn hồ sơ đang hoạt động ở một nhà trọ. Chủ trọ cần ngưng hồ sơ đó trước.",
            UserRoles.Resident when await context.Set<Resident>().AnyAsync(r => r.UserId == user.Id && r.Status == ActiveStatus.Active, cancellationToken)
                => "Cư dân đang thuê phòng. Hãy làm thủ tục trả phòng trước khi đổi vai trò.",
            UserRoles.Provider when await context.Set<SmartLiving.Domain.Entities.ServiceProvider>().AnyAsync(p => p.UserId == user.Id && p.Status == ProviderStatus.Approved, cancellationToken)
                => "Nhà cung cấp còn hồ sơ đang hiển thị. Hãy tạm ngưng hồ sơ trước khi đổi vai trò.",
            _ => null,
        };
        if (reason is not null)
        {
            throw new BusinessException(ErrorKind.Conflict, "ROLE_HAS_LIVE_DATA", reason, "role");
        }
    }

    /// <summary>
    /// Signs the account out everywhere at once: refresh tokens are revoked in the database and the access tokens already
    /// issued are denied, so a locked account or a former role stops working on the next request (UC-93, UC-94, BR-04).
    /// </summary>
    public async Task SignOutEverywhereAsync(Guid userId, CancellationToken cancellationToken)
    {
        _ = cancellationToken;      // a security revocation is not abandoned half-way because the caller went away
        await refreshTokens.RevokeAllActiveAsync(userId, Now, CancellationToken.None);
        await revokedAccessTokens.RevokeAllForUserAsync(userId, CancellationToken.None);
    }

    /// <summary>Adds the audit entry and saves it together with the change it describes.</summary>
    public async Task SaveWithAuditAsync(string action, Guid actorId, User target, string? detail, CancellationToken cancellationToken)
    {
        var http = httpContextAccessor.HttpContext;
        var traceId = http?.TraceIdentifier;
        await auditLogs.AddAsync(new AuditLog(Guid.NewGuid(), actorId, action, nameof(User), target.Id.ToString(), detail,
            http?.Connection.RemoteIpAddress?.ToString(), traceId is { Length: > MaxIdLength } ? traceId[..MaxIdLength] : traceId, Now),
            cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
