namespace SmartLiving.Api.Features.ServiceProviders;

public sealed class ReinstateProviderHandler(ServiceProviderAccessService access)
{
    public Task<ServiceProviderResponse> HandleAsync(Guid id, Guid administratorId, CancellationToken cancellationToken) =>
        access.LiftSuspensionAsync(id, administratorId, cancellationToken);
}
