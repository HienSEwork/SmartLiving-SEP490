using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.Utilities;

public sealed class RecordTransferWaterReadingsHandler(ElectricityReadingService service)
{
    public Task<IReadOnlyList<MeterReadingResponse>> HandleAsync(TransferWaterRequest request, Guid owner, CancellationToken cancellationToken) =>
        service.TransferAsync(UtilityType.Water, request.ToTransfer(), owner, cancellationToken);
}
