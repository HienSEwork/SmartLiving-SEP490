namespace SmartLiving.Api.Features.Discovery;

/// <summary>FE-15 Nearby Service / FE-16 Location &amp; Map business logic (owner: VinhLT).</summary>
public interface IDiscoveryService
{
    /// <exception cref="Domain.Exceptions.BusinessException">MSG03 when the coordinates or radius are out of range.</exception>
    Task<IReadOnlyList<NearbyResponse>> SearchNearbyAsync(NearbySearchRequest request, CancellationToken cancellationToken);
}
