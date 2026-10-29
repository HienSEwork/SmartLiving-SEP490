namespace SmartLiving.Api.Features.ResidentPortal;

public sealed class ListMyUtilitiesHandler(MyHomeService home)
{
    public Task<MyUtilitiesResponse> HandleAsync(Guid userId, CancellationToken cancellationToken) => home.GetUtilitiesAsync(userId, cancellationToken);
}
