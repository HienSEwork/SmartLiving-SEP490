using SmartLiving.Api.Common;
using SmartLiving.Infrastructure.Storage;

namespace SmartLiving.Api.Features.Payments;

public sealed class GetPaymentEvidenceHandler(PaymentAccessService access, IFileStorage fileStorage)
{
    /// <exception cref="Domain.Exceptions.BusinessException">NOT_FOUND outside the caller's scope or when no receipt is stored.</exception>
    public async Task<EvidenceFile> HandleAsync(Actor actor, Guid paymentId, CancellationToken cancellationToken)
    {
        var row = await access.GetPaymentRowAsync(PaymentAccessService.ScopeOf(actor), paymentId, cancellationToken);
        if (row.EvidenceUrl is not { Length: > 0 } path)
        {
            throw PaymentEvidence.NotFound();
        }
        var stream = await fileStorage.OpenReadAsync(path, cancellationToken) ?? throw PaymentEvidence.NotFound();
        return new EvidenceFile(stream, PaymentEvidence.ContentTypeOf(path), Path.GetFileName(path));
    }
}
