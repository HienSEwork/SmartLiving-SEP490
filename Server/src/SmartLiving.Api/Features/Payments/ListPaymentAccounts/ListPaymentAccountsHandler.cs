using SmartLiving.Api.Common;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Payments;

public sealed class ListPaymentAccountsHandler(IPaymentAccountRepository accountRepository)
{
    /// <summary>Every active Mini-House of the owner; houses without an account are listed as not configured.</summary>
    public async Task<IReadOnlyList<PaymentAccountResponse>> HandleAsync(Actor actor, CancellationToken cancellationToken) =>
        (await accountRepository.ListForOwnerAsync(actor.UserId, cancellationToken)).Select(PaymentMapping.ToResponse).ToList();
}
