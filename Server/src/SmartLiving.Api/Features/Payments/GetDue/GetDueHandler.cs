using SmartLiving.Api.Common;

namespace SmartLiving.Api.Features.Payments;

public sealed class GetDueHandler(PaymentAccessService access)
{
    /// <exception cref="Domain.Exceptions.BusinessException">NOT_FOUND when the due does not exist or is outside the caller's scope.</exception>
    public async Task<DueDetailResponse> HandleAsync(Actor actor, Guid id, CancellationToken cancellationToken)
    {
        var scope = PaymentAccessService.ScopeOf(actor);
        await access.RefreshAsync(scope, cancellationToken);
        return await access.BuildDetailAsync(scope, id, cancellationToken);
    }
}
