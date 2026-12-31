using AutoMapper;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.LocalServices;

public sealed class ListLocalServicesHandler(
    ILocalServiceRepository localServiceRepository, IServiceProviderRepository providerRepository,
    IServiceCategoryRepository categories, IMapper mapper)
{
    public async Task<IReadOnlyList<LocalServiceResponse>> HandleAsync(CancellationToken cancellationToken)
    {
        var entities = await localServiceRepository.FindAsync(s => s.IsActive && s.PublishStatus == PublishStatus.Published, cancellationToken);
        var approvedIds = (await providerRepository.FindAsync(p => p.Status == ProviderStatus.Approved, cancellationToken)).Select(p => p.Id).ToHashSet();
        var categoryIds = (await categories.FindAsync(c => c.IsActive, cancellationToken)).Select(c => c.Id).ToHashSet();
        return mapper.Map<List<LocalServiceResponse>>(entities.Where(s => approvedIds.Contains(s.ProviderId) && s.CategoryIds.Any(categoryIds.Contains)));
    }
}
