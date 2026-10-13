namespace SmartLiving.Api.Features.ServiceProviders;

public sealed class DeactivateProviderHandler(ServiceProviderAccessService access)
{
    public Task<ServiceProviderResponse> HandleAsync(Guid id, CancellationToken cancellationToken) =>
        access.DeactivateAsync(id, cancellationToken);
}
