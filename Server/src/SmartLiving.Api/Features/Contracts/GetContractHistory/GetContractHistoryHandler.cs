using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.Contracts;

/// <summary>UC-103 status-change history of a contract (BR-47), oldest first.</summary>
public sealed class GetContractHistoryHandler(ContractService contracts, SmartLivingDbContext context)
{
    public async Task<IReadOnlyList<ContractHistoryItem>> HandleAsync(Guid id, Guid ownerId, CancellationToken cancellationToken)
    {
        await contracts.GetManagedAsync(id, ownerId, cancellationToken);
        var entityId = id.ToString();
        return await (
                from log in context.Set<AuditLog>().AsNoTracking()
                where log.EntityName == ContractService.EntityName && log.EntityId == entityId
                join user in context.Set<User>().AsNoTracking() on log.ActorUserId equals user.Id into actors
                from actor in actors.DefaultIfEmpty()
                orderby log.CreatedAt, log.Id
                select new ContractHistoryItem(log.Action, log.Detail, actor != null ? actor.DisplayName : null, log.CreatedAt))
            .ToListAsync(cancellationToken);
    }
}
