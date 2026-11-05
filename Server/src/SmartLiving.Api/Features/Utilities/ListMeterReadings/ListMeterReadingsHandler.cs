namespace SmartLiving.Api.Features.Utilities;

public sealed class ListMeterReadingsHandler(ElectricityReadingService service)
{
    public Task<IReadOnlyList<MeterReadingResponse>> HandleAsync(Guid owner, Guid? roomId, string? periodMonth, CancellationToken cancellationToken) =>
        service.ListAsync(owner, roomId, periodMonth, cancellationToken);
}
