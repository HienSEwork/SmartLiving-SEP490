using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.LocalServices;

public sealed class ListServiceCategoriesHandler(IServiceCategoryRepository categories)
{
    public async Task<IReadOnlyList<ServiceCategoryResponse>> HandleAsync(bool includeInactive, CancellationToken cancellationToken) =>
        (await categories.GetAllAsync(cancellationToken)).Where(c => includeInactive || c.IsActive).OrderBy(c => c.SortOrder).ThenBy(c => c.Name)
            .Select(LocalServiceRules.MapCategory).ToList();
}
