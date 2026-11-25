namespace SmartLiving.Api.Features.ServiceProviders;

/// <summary>Administrator suspension; <see cref="Reason"/> is required and sent to the provider.</summary>
public sealed record SuspendProviderRequest(string? Reason);

public sealed class DeactivateProviderHandler(ServiceProviderAccessService access)
{
    public Task<ServiceProviderResponse> HandleAsync(Guid id, Guid administratorId, SuspendProviderRequest request, CancellationToken cancellationToken) =>
        access.SuspendAsync(id, administratorId, request.Reason, cancellationToken);
}
