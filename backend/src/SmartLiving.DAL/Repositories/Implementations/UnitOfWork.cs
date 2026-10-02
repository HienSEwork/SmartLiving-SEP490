using Microsoft.EntityFrameworkCore;
using SmartLiving.DAL.Context;
using SmartLiving.DAL.Repositories.Interfaces;

namespace SmartLiving.DAL.Repositories.Implementations;

public sealed class UnitOfWork(SmartLivingDbContext context) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken) => context.SaveChangesAsync(cancellationToken);

    public async Task ExecuteInTransactionAsync(Func<CancellationToken, Task> work, CancellationToken cancellationToken)
    {
        var strategy = context.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async ct =>
        {
            await using var transaction = await context.Database.BeginTransactionAsync(ct);
            await work(ct);
            await context.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }, cancellationToken);
    }
}
