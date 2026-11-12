using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.Utilities;

public sealed class RecordWaterMeterReadingHandler(ElectricityReadingService service)
{
    public Task<MeterReadingResponse> HandleAsync(WaterReadingRequest request, Guid owner, CancellationToken cancellationToken) =>
        service.SaveAsync(UtilityType.Water, request.ToReading(), owner, null, cancellationToken);
}
