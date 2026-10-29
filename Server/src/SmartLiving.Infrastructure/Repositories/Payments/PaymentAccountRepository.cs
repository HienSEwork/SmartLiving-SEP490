using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class PaymentAccountRepository(SmartLivingDbContext context)
    : GenericRepository<PaymentAccount>(context), IPaymentAccountRepository
{
    public async Task<IReadOnlyList<PaymentAccountRow>> ListForOwnerAsync(Guid ownerId, CancellationToken cancellationToken)
    {
        var rows = await (
                from house in Context.MiniHouses.AsNoTracking()
                where house.OwnerId == ownerId && house.Status == ActiveStatus.Active
                join account in Set.AsNoTracking() on house.Id equals account.MiniHouseId into accounts
                from account in accounts.DefaultIfEmpty()
                select new { house.Id, house.Name, Account = account })
            .ToListAsync(cancellationToken);
        return rows.OrderBy(r => r.Name).Select(r => new PaymentAccountRow(r.Id, r.Name, r.Account)).ToList();
    }

    public Task<PaymentAccount?> FindForMiniHouseAsync(Guid miniHouseId, CancellationToken cancellationToken) =>
        Set.AsNoTracking().FirstOrDefaultAsync(a => a.MiniHouseId == miniHouseId, cancellationToken);
}
