using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Payments;

public sealed class RemindOverdueDuesHandler(IMonthlyDueRepository dueRepository, PaymentAccessService access)
{
    /// <summary>
    /// Reminds the resident of every overdue due of the owner. Dues reminded in the last
    /// <see cref="PaymentRules.RemindCooldownHours"/> hours and residents without a login are skipped and counted.
    /// </summary>
    public async Task<RemindDuesResponse> HandleAsync(Actor actor, CancellationToken cancellationToken)
    {
        var scope = PaymentAccessService.ScopeOf(actor);
        await access.RefreshAsync(scope, cancellationToken);
        var overdue = (await dueRepository.ListOpenAsync(scope, cancellationToken))
            .Where(d => d.Status == MonthlyDueStatus.Overdue && d.Outstanding() > 0)
            .ToList();
        if (overdue.Count == 0)
        {
            return new RemindDuesResponse(0, 0);
        }
        var rows = (await dueRepository.ListRowsAsync(scope, new MonthlyDueFilter(null, MonthlyDueStatus.Overdue, null), cancellationToken))
            .ToDictionary(r => r.Id);

        var reminded = new List<MonthlyDueRow>();
        foreach (var due in overdue)
        {
            if (rows.TryGetValue(due.Id, out var row) && RemindRules.CanRemind(row, due, access.Now))
            {
                due.MarkReminded(access.Now);
                await access.AuditAsync(actor, PaymentAuditAction.RemindDue, nameof(MonthlyDue), due.Id, "Overdue reminder.", cancellationToken);
                reminded.Add(row);
            }
        }
        if (reminded.Count > 0)
        {
            await access.SaveAsync(cancellationToken);
        }
        foreach (var row in reminded)
        {
            await RemindRules.NotifyAsync(access, row, cancellationToken);
        }
        return new RemindDuesResponse(reminded.Count, overdue.Count - reminded.Count);
    }
}
