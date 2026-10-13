using AutoMapper;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.ServiceProviders;

public sealed class GetProviderByIdHandler(IServiceProviderRepository serviceProviderRepository, IMapper mapper)
{
    /// <exception cref="BusinessException">NOT_FOUND when the provider does not exist or is not approved.</exception>
    public async Task<ServiceProviderResponse> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await serviceProviderRepository.GetByIdAsync(id, cancellationToken)
            ?? throw BusinessException.NotFound("service provider");
        if (entity.Status != ProviderStatus.Approved) throw BusinessException.NotFound("service provider");
        return mapper.Map<ServiceProviderResponse>(entity);
    }
}
