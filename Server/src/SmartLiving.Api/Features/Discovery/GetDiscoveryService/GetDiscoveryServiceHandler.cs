using AutoMapper;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Discovery;

public sealed class GetDiscoveryServiceHandler(ILocalServiceRepository services, IServiceProviderRepository providers,
    IServiceCategoryRepository categories, IGenericRepository<ProviderPhoto> photos,
    IGenericRepository<ServicePhoto> servicePhotos, IMapper mapper)
{
    public async Task<DiscoveryServiceResponse> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var listing = await services.GetByIdAsync(id, cancellationToken);
        if (listing is null || !listing.IsActive || listing.PublishStatus != PublishStatus.Published)
            throw BusinessException.NotFound("published service");
        var provider = await providers.GetByIdAsync(listing.ProviderId, cancellationToken);
        var active = await categories.FindAsync(c => listing.CategoryIds.Contains(c.Id) && c.IsActive, cancellationToken);
        if (provider is null || provider.Status != ProviderStatus.Approved || active.Count == 0)
            throw BusinessException.NotFound("published service");
        var location = DiscoveryProfile.Location(listing, provider) ?? throw BusinessException.NotFound("service location");
        var providerPhotos = (await photos.FindAsync(p => p.ProviderId == provider.Id, cancellationToken))
            .OrderBy(p => p.Kind == ProviderPhotoKind.Storefront ? 0 : 1).ThenBy(p => p.CreatedAt)
            .Select(p => new DiscoveryPhoto(p.Id, p.Kind)).ToList();
        var servicePhotoIds = (await servicePhotos.FindAsync(p => p.ServiceId == listing.Id, cancellationToken))
            .OrderBy(p => p.SortOrder).Select(p => p.Id).ToList();
        return DiscoveryProfile.Complete(mapper.Map<DiscoveryServiceResponse>(listing), provider, active, location.Latitude, location.Longitude) with { Photos = providerPhotos, ServicePhotoIds = servicePhotoIds };
    }
}
