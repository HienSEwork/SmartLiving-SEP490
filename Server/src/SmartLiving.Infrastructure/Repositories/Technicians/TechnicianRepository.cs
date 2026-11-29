using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class TechnicianRepository(SmartLivingDbContext context)
    : GenericRepository<Technician>(context), ITechnicianRepository
{
    public Task<Technician?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken) =>
        Set.FirstOrDefaultAsync(t => t.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<Technician>> SearchAsync(TechnicianFilter filter, CancellationToken cancellationToken)
    {
        var query = Set.AsNoTracking();
        if (filter.OwnerId is { } ownerId)
        {
            query = query.Where(t => t.OwnerId == ownerId);
        }
        // LIKE is case-insensitive on both SQL Server (CI collation) and SQLite (ASCII).
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var pattern = $"%{EscapeLike(filter.Search.Trim())}%";
            query = query.Where(t => EF.Functions.Like(t.FullName, pattern, "\\") || EF.Functions.Like(t.Phone, pattern, "\\"));
        }
        if (filter.Specialty is { } specialty)
        {
            var pattern = EscapeLike(specialty);
            query = query.Where(t => EF.Functions.Like(t.Specialty, pattern, "\\"));
        }
        if (filter.Status is { } status)
        {
            query = query.Where(t => t.Status == status);
        }
        if (filter.Availability is { } availability)
        {
            query = query.Where(t => t.Availability == availability);
        }
        if (filter.AccountActive == true)
        {
            query = query.Where(t => t.UserId != null
                && Context.Set<User>().Any(u => u.Id == t.UserId && u.Status == UserStatus.Active));
        }
        return await query.OrderBy(t => t.FullName).ToListAsync(cancellationToken);
    }

    public Task<bool> IsAccountActiveAsync(Guid userId, CancellationToken cancellationToken) =>
        Context.Set<User>().AnyAsync(u => u.Id == userId && u.Status == UserStatus.Active, cancellationToken);

    public Task<bool> PhoneExistsAsync(Guid ownerId, string phone, Guid? exceptTechnicianId, CancellationToken cancellationToken) =>
        Set.AnyAsync(t => t.OwnerId == ownerId && t.Phone == phone && t.Id != exceptTechnicianId, cancellationToken);

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal)
            .Replace("[", "\\[", StringComparison.Ordinal);
}
