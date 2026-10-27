using SmartLiving.Api.Common;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Payments;

public sealed class ListDuesHandler(IMonthlyDueRepository dueRepository, PaymentAccessService access)
{
    /// <exception cref="Domain.Exceptions.BusinessException">MSG03 for an invalid period or status.</exception>
    public async Task<IReadOnlyList<DueResponse>> HandleAsync(Actor actor, string? period, string? status, Guid? miniHouseId,
        CancellationToken cancellationToken)
    {
        var filter = new MonthlyDueFilter(PaymentRules.Period(period), PaymentRules.Status(status, PaymentRules.DueStatuses), miniHouseId);
        var scope = PaymentAccessService.ScopeOf(actor);
        await access.RefreshAsync(scope, cancellationToken);
        var rows = await dueRepository.ListRowsAsync(scope, filter, cancellationToken);
        return rows.Select(r => PaymentMapping.ToResponse(r, access.Today)).ToList();
    }
}
