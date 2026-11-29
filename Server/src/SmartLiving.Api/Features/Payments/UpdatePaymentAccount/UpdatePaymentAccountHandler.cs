using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Payments;

public sealed class UpdatePaymentAccountHandler(
    IPaymentAccountRepository accountRepository,
    IMonthlyDueRepository dueRepository,
    PaymentAccessService access)
{
    /// <summary>Creates or replaces the account; residents see it on their dues and in the payment reminders.</summary>
    /// <exception cref="BusinessException">MSG02 / MSG03 for invalid values, NOT_FOUND for another owner's or an inactive Mini-House.</exception>
    public async Task<PaymentAccountResponse> HandleAsync(Actor actor, Guid miniHouseId, UpdatePaymentAccountRequest request,
        CancellationToken cancellationToken)
    {
        var bankName = PaymentRules.BankName(request.BankName);
        var accountNumber = PaymentRules.AccountNumber(request.AccountNumber);
        var holder = PaymentRules.AccountHolder(request.AccountHolder);
        var note = PaymentRules.AccountNote(request.Note);
        if (!await dueRepository.IsActiveMiniHouseOfOwnerAsync(actor.UserId, miniHouseId, cancellationToken))
        {
            throw BusinessException.NotFound("mini-house");     // BR-05: never reveal another owner's house
        }

        var account = await accountRepository.GetByIdAsync(miniHouseId, cancellationToken);
        if (account is null)
        {
            await accountRepository.AddAsync(new PaymentAccount(miniHouseId, bankName, accountNumber, holder, note, actor.UserId, access.Now),
                cancellationToken);
        }
        else
        {
            account.Update(bankName, accountNumber, holder, note, actor.UserId, access.Now);
        }
        await access.AuditAsync(actor, PaymentAuditAction.UpdatePaymentAccount, nameof(PaymentAccount), miniHouseId,
            $"{bankName} {accountNumber} {holder}", cancellationToken);
        await access.SaveAsync(cancellationToken);

        var saved = (await accountRepository.ListForOwnerAsync(actor.UserId, cancellationToken)).First(r => r.MiniHouseId == miniHouseId);
        return PaymentMapping.ToResponse(saved);
    }
}
