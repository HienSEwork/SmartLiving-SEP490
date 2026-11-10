namespace SmartLiving.Api.Features.Utilities;

public sealed class RecordTransferElectricityReadingsHandler(ElectricityReadingService service)
{
    public Task<IReadOnlyList<MeterReadingResponse>> HandleAsync(TransferElectricityRequest request, Guid owner, CancellationToken cancellationToken) =>
        service.TransferAsync(request, owner, cancellationToken);
}
