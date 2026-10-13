using AutoMapper;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.LocalServices;

public sealed class ListMyLocalServicesHandler(
    ILocalServiceRepository localServiceRepository, IServiceProviderRepository providerRepository, IMapper mapper)
{
    public async Task<IReadOnlyList<LocalServiceResponse>> HandleAsync(Guid userId, CancellationToken cancellationToken)
    {
        var provider = await providerRepository.FindAsync(p => p.UserId == userId, cancellationToken) is [var mine, ..] ? mine : null;
        return provider is null ? [] : mapper.Map<List<LocalServiceResponse>>(
            (await localServiceRepository.FindAsync(s => s.ProviderId == provider.Id, cancellationToken)).OrderByDescending(s => s.UpdatedAt));
    }
}
