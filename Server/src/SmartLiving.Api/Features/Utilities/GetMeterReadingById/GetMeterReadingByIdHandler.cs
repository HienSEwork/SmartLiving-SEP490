namespace SmartLiving.Api.Features.Utilities;

public sealed class GetMeterReadingByIdHandler(ElectricityReadingService service)
{
    public async Task<MeterReadingResponse> HandleAsync(Guid id, Guid owner, CancellationToken cancellationToken) =>
        service.Response(await service.GetAsync(id, owner, cancellationToken));
}
