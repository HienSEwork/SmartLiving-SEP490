using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class AuthOtpRepository(SmartLivingDbContext context)
    : GenericRepository<AuthOtp>(context), IAuthOtpRepository
{
    public Task<AuthOtp?> GetLatestAsync(Guid userId, string purpose, CancellationToken cancellationToken) =>
        Set.Where(o => o.UserId == userId && o.Purpose == purpose)
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<AuthOtp>> ListOpenAsync(Guid userId, string purpose, CancellationToken cancellationToken) =>
        await Set.Where(o => o.UserId == userId && o.Purpose == purpose && o.ConsumedAt == null)
            .ToListAsync(cancellationToken);
}
