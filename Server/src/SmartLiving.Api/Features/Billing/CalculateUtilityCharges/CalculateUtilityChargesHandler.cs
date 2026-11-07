using SmartLiving.Api.Common;

namespace SmartLiving.Api.Features.Billing;

public sealed class CalculateUtilityChargesHandler(BillingService billing)
{
    /// <summary>
    /// Consumption × the Mini-House rate of the period for every room in scope (BR-26, BR-28), including the move-out
    /// segment of a resident who transferred in (UC-42). Nothing is saved; rooms that cannot be billed carry the reason
    /// (reading or rate missing, bill already issued, nobody to bill).
    /// </summary>
    /// <exception cref="Domain.Exceptions.BusinessException">MSG02 / MSG03 for a missing or invalid period.</exception>
    public async Task<IReadOnlyList<RoomChargeResponse>> HandleAsync(Actor actor, string? periodMonth, Guid? miniHouseId, Guid? roomId,
        CancellationToken cancellationToken)
    {
        var (period, start, end) = BillingRules.Period(periodMonth, billing.Today);
        var plans = await billing.PlanAsync(actor.UserId, period, start, end, miniHouseId, roomId, cancellationToken);
        return plans.Select(p => BillingService.ToResponse(p, period)).ToList();
    }
}
