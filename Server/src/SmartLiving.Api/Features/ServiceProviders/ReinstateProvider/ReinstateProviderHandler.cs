namespace SmartLiving.Api.Features.ServiceProviders;

public sealed class ReinstateProviderHandler(ServiceProviderAccessService access)
{
    public Task<ServiceProviderResponse> HandleAsync(Guid id, CancellationToken cancellationToken) =>
        access.LiftSuspensionAsync(id, cancellationToken);
}
