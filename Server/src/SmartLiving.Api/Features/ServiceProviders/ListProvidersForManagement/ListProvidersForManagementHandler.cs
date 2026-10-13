using AutoMapper;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.ServiceProviders;

public sealed class ListProvidersForManagementHandler(IServiceProviderRepository serviceProviderRepository, IMapper mapper)
{
    public async Task<IReadOnlyList<ServiceProviderResponse>> HandleAsync(CancellationToken cancellationToken) =>
        mapper.Map<List<ServiceProviderResponse>>(await serviceProviderRepository.GetAllAsync(cancellationToken));
}
