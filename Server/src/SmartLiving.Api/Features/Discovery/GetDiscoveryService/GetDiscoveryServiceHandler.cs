using AutoMapper;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Discovery;

public sealed class GetDiscoveryServiceHandler(ILocalServiceRepository services, IServiceProviderRepository providers,
    IServiceCategoryRepository categories, IMapper mapper)
{
    public async Task<DiscoveryServiceResponse> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var listing = await services.GetByIdAsync(id, cancellationToken);
        if (listing is null || !listing.IsActive || listing.PublishStatus != PublishStatus.Published)
            throw BusinessException.NotFound("published service");
        var provider = await providers.GetByIdAsync(listing.ProviderId, cancellationToken);
        var category = await categories.GetByIdAsync(listing.CategoryId, cancellationToken);
        if (provider is null || provider.Status != ProviderStatus.Approved || category is null || !category.IsActive)
            throw BusinessException.NotFound("published service");
        var location = DiscoveryProfile.Location(listing, provider) ?? throw BusinessException.NotFound("service location");
        return DiscoveryProfile.Complete(mapper.Map<DiscoveryServiceResponse>(listing), provider, category, location.Latitude, location.Longitude);
    }
}
