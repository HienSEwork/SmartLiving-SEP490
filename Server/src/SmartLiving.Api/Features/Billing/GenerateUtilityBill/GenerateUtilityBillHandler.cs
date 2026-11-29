using SmartLiving.Api.Common;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Billing;

public sealed class GenerateUtilityBillHandler(BillingService billing, IInvoiceRepository invoices)
{
    /// <summary>
    /// One official bill per room and period (BR-30), addressed to the room representative, stored as Issued with one
    /// line per charged reading, which is then locked (BR-27); the residents are notified.
    /// </summary>
    /// <exception cref="BusinessException">
    /// MSG02 / MSG03 for a missing or invalid room or period; NOT_FOUND for a room outside the owner's scope (BR-05);
    /// MSG04 when the room already has a bill for the period; READING_REQUIRED when a reading of the period is missing;
    /// RATE_REQUIRED when a rate is missing; NO_RESIDENT when nobody lived in the room during the period.
    /// </exception>
    public async Task<InvoiceResponse> HandleAsync(Actor actor, GenerateUtilityBillRequest request, CancellationToken cancellationToken)
    {
        if (request.RoomId is not { } roomId)
        {
            throw BillingRules.Required("roomId", "Vui lòng chọn phòng.");
        }
        var (period, start, end) = BillingRules.Period(request.PeriodMonth, billing.Today);
        var plans = await billing.PlanAsync(actor.UserId, period, start, end, null, roomId, cancellationToken);
        var plan = plans.Count == 1 ? plans[0] : throw BusinessException.NotFound("room");
        Ensure(plan);

        var invoice = await billing.IssueAsync(plan, period, actor, cancellationToken);
        await billing.SaveAsync(cancellationToken);
        await billing.NotifyIssuedAsync(plan, invoice, cancellationToken);

        var row = await invoices.GetRowAsync(BillingService.ScopeOf(actor), invoice.Id, cancellationToken)
                  ?? throw BusinessException.NotFound("invoice");
        return (await billing.ResponsesAsync([row], cancellationToken))[0];
    }

    /// <summary>A plan that is not ready becomes the error of UC-43 (A1 / A2).</summary>
    public static void Ensure(ChargePlan plan)
    {
        var reason = $"Phòng {plan.Room.RoomCode}: {plan.Reason}";
        switch (plan.Status)
        {
            case ChargeStatus.Ready:
                return;
            case ChargeStatus.Billed:
                throw BillingRules.Conflict("MSG04", reason, "periodMonth");
            case ChargeStatus.NoReadings:
            case ChargeStatus.MissingReading:
                throw BillingRules.Conflict("READING_REQUIRED", reason + " Hãy chốt số ở trang Chỉ số điện nước.", "periodMonth");
            case ChargeStatus.MissingRate:
                throw BillingRules.Conflict("RATE_REQUIRED", reason + " Hãy cài đơn giá trước khi tạo hóa đơn.", "periodMonth");
            default:
                throw BillingRules.Conflict("NO_RESIDENT", reason, "roomId");
        }
    }
}
