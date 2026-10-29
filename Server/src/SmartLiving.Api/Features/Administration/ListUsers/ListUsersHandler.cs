using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.Administration;

/// <summary>UC-92 Manage System Users: users with role, status and last login, searchable by email, name and role.</summary>
public sealed class ListUsersHandler(SmartLivingDbContext context)
{
    public async Task<IReadOnlyList<UserAdminResponse>> HandleAsync(ListUsersQuery query, CancellationToken cancellationToken)
    {
        var users = context.Set<User>().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            // LIKE is case-insensitive under the default SQL Server collation (and for ASCII in SQLite).
            var pattern = $"%{query.Search.Trim()}%";
            users = users.Where(u => EF.Functions.Like(u.Email, pattern) || EF.Functions.Like(u.DisplayName, pattern));
        }
        if (!string.IsNullOrWhiteSpace(query.Role))
        {
            var role = query.Role.Trim().ToUpperInvariant();
            users = users.Where(u => u.Role == role);
        }
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = query.Status.Trim().ToUpperInvariant();
            users = users.Where(u => u.Status == status);
        }

        var list = await users.OrderByDescending(u => u.CreatedAt).ToListAsync(cancellationToken);
        return list.Select(UserAdminResponse.From).ToList();
    }
}
