using AutoMapper;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.ServiceProviders;

public sealed class ListProvidersHandler(IServiceProviderRepository serviceProviderRepository, IMapper mapper)
{
    public async Task<IReadOnlyList<ServiceProviderResponse>> HandleAsync(CancellationToken cancellationToken)
    {
        var entities = await serviceProviderRepository.FindAsync(p => p.Status == ProviderStatus.Approved, cancellationToken);
        return mapper.Map<List<ServiceProviderResponse>>(entities);
    }
}
