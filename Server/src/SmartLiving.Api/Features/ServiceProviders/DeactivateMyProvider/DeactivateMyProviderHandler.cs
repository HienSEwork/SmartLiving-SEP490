namespace SmartLiving.Api.Features.ServiceProviders;

public sealed class DeactivateMyProviderHandler(ServiceProviderAccessService access)
{
    public async Task<ServiceProviderResponse> HandleAsync(Guid userId, CancellationToken cancellationToken) =>
        await access.DeactivateAsync((await access.GetMineAsync(userId, cancellationToken)).Id, cancellationToken);
}
