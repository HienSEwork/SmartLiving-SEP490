namespace SmartLiving.Api.Features.Utilities;

public sealed class UpdateElectricityReadingHandler(ElectricityReadingService service)
{
    public Task<MeterReadingResponse> HandleAsync(Guid id, ElectricityReadingRequest request, Guid owner, CancellationToken cancellationToken) =>
        service.SaveAsync(request, owner, id, cancellationToken);
}
