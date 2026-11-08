using SmartLiving.Api.Common;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;
using SmartLiving.Infrastructure.Storage;

namespace SmartLiving.Api.Features.Payments;

public sealed class SubmitPaymentReportHandler(
    IMonthlyDueRepository dueRepository,
    IPaymentRepository paymentRepository,
    IFileStorage fileStorage,
    PaymentAccessService access)
{
    /// <summary>
    /// The resident reports a payment against one of their dues. It is created Pending and does not change the due
    /// until the owner confirms it. The amount cannot exceed what is still payable (outstanding minus the payments
    /// already waiting for confirmation), so the resident cannot report the same money twice.
    /// </summary>
    /// <exception cref="Domain.Exceptions.BusinessException">
    /// MSG02 / MSG03 for invalid input or an amount above the payable balance, NOT_FOUND for another resident's due,
    /// DUE_ALREADY_PAID / DUE_CANCELLED when nothing can be paid.
    /// </exception>
    public async Task<DueDetailResponse> HandleAsync(Actor actor, Guid dueId, SubmitPaymentReportRequest request, EvidenceUpload? evidence,
        CancellationToken cancellationToken)
    {
        var amount = PaymentRules.Amount(request.Amount);
        var method = PaymentRules.Method(request.Method);
        var reference = PaymentRules.ReportReference(request.ReferenceCode, method, evidence is { Length: > 0 });
        var paidAt = PaymentRules.PaidAt(request.PaidAt, access.Now);
        var receipt = await PaymentEvidence.ReadAsync(evidence, cancellationToken);

        try
        {
            var scope = PaymentAccessService.ScopeOf(actor);
            await access.RefreshAsync(scope, cancellationToken);
            var row = await access.GetDueRowAsync(scope, dueId, cancellationToken);
            if (method == PaymentMethod.BankTransfer && !await access.HasAccountAsync(row.MiniHouseId, cancellationToken))
            {
                throw PaymentRules.NoAccount();
            }
            var due =await dueRepository.GetByIdAsync(dueId, cancellationToken)
                ?? throw Domain.Exceptions.BusinessException.NotFound("monthly due");
            if (due.Status == MonthlyDueStatus.Cancelled || due.Outstanding() == 0)
            {
                throw PaymentRules.DueClosed(due);
            }
            var payable = Math.Max(0, due.Outstanding() - row.PendingAmount);
            if (payable == 0)
            {
                throw PaymentRules.Invalid("amount", "The whole balance is already waiting for the owner's confirmation.");
            }
            if (amount > payable)
            {
                throw PaymentRules.Invalid("amount", $"The amount cannot exceed the payable balance of {PaymentRules.Money(payable)}.");
            }

            var now = access.Now;
            var payment = new Payment(Guid.NewGuid(), dueId, amount, method, reference, paidAt, actor.UserId, now);
            if (receipt is { } file)
            {
                payment.AttachEvidence(await fileStorage.StorePrivateAsync(file.Content, $"receipt{file.Extension}", file.ContentType, cancellationToken));
            }
            await paymentRepository.AddAsync(payment, cancellationToken);
            await access.SaveAsync(cancellationToken);

            var proof = (reference, receipt) switch
            {
                ({ } code, not null) => $"mã {code}, có ảnh biên lai",
                ({ } code, null) => $"mã {code}",
                _ => "có ảnh biên lai",
            };
            var how = method == PaymentMethod.BankTransfer ? $"chuyển khoản ({proof})" : "tiền mặt";
            await access.NotifyOwnerAsync(row, "Cư dân báo đã thanh toán",
                $"{row.ResidentName} (phòng {row.RoomCode}, {row.MiniHouseName}) báo đã thanh toán {PaymentRules.Money(amount)} "
                + $"bằng {how} cho kỳ {row.PeriodMonth}. Vui lòng kiểm tra và xác nhận.",
                cancellationToken);
            return await access.BuildDetailAsync(scope, dueId, cancellationToken);
        }
        finally
        {
            if (receipt is { } file)
            {
                await file.Content.DisposeAsync();
            }
        }
    }
}
