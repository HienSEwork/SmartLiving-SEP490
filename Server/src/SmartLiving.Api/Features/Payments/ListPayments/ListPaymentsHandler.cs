using SmartLiving.Api.Common;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Payments;

public sealed class ListPaymentsHandler(IPaymentRepository paymentRepository)
{
    /// <exception cref="Domain.Exceptions.BusinessException">MSG03 for an invalid period or status.</exception>
    public async Task<IReadOnlyList<PaymentResponse>> HandleAsync(Actor actor, string? period, string? status, Guid? miniHouseId,
        Guid? dueId, CancellationToken cancellationToken)
    {
        var filter = new PaymentFilter(dueId, PaymentRules.Period(period), PaymentRules.Status(status, PaymentRules.PaymentStatuses), miniHouseId);
        var rows = await paymentRepository.ListRowsAsync(PaymentAccessService.ScopeOf(actor), filter, cancellationToken);
        return rows.Select(PaymentMapping.ToResponse).ToList();
    }
}
