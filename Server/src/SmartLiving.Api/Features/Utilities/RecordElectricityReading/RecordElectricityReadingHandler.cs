namespace SmartLiving.Api.Features.Utilities;

public sealed class RecordElectricityReadingHandler(ElectricityReadingService service)
{
    public Task<MeterReadingResponse> HandleAsync(ElectricityReadingRequest request, Guid owner, CancellationToken cancellationToken) =>
        service.SaveAsync(request, owner, null, cancellationToken);
}
