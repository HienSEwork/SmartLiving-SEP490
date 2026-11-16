using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.Utilities;

public sealed class UpdateWaterMeterReadingHandler(ElectricityReadingService service)
{
    public Task<MeterReadingResponse> HandleAsync(Guid id, WaterReadingRequest request, Guid owner, CancellationToken cancellationToken) =>
        service.SaveAsync(UtilityType.Water, request.ToReading(), owner, id, cancellationToken);
}
