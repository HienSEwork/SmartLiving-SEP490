using AutoMapper;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.ServiceProviders;

public sealed class GetMyProviderHandler(IServiceProviderRepository serviceProviderRepository, IMapper mapper)
{
    public async Task<ServiceProviderResponse?> HandleAsync(Guid userId, CancellationToken cancellationToken)
    {
        var matches = await serviceProviderRepository.FindAsync(p => p.UserId == userId, cancellationToken);
        return matches.Count == 0 ? null : mapper.Map<ServiceProviderResponse>(matches[0]);
    }
}
