using AutoMapper;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.LocalServices;

public sealed class GetLocalServiceByIdHandler(
    LocalServiceAccessService access, IServiceProviderRepository providerRepository, IServiceCategoryRepository categories, IMapper mapper)
{
    public async Task<LocalServiceResponse> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await access.GetListingAsync(id, cancellationToken);
        if (!entity.IsActive || entity.PublishStatus != PublishStatus.Published
            || !await categories.AnyAsync(c => entity.CategoryIds.Contains(c.Id) && c.IsActive, cancellationToken))
            throw BusinessException.NotFound("local service");
        var provider = await providerRepository.GetByIdAsync(entity.ProviderId, cancellationToken);
        if (provider is null || provider.Status != ProviderStatus.Approved) throw BusinessException.NotFound("service provider");
        var response = mapper.Map<LocalServiceResponse>(entity);
        return response with { Latitude = response.Latitude ?? provider.Latitude, Longitude = response.Longitude ?? provider.Longitude };
    }
}
