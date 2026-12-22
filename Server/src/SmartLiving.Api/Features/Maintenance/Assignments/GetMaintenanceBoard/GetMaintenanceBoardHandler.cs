using AutoMapper;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>UC-50 filter and sort. <see cref="SortBy"/>: <c>priority</c> (default) or <c>createdAt</c>; <see cref="SortDirection"/>: <c>asc</c> or <c>desc</c>.</summary>
public sealed record MaintenanceBoardQuery(Guid? MiniHouseId, string? Priority, string? SortBy, string? SortDirection);

public sealed class GetMaintenanceBoardHandler(IMaintenanceRequestRepository requestRepository, IMapper mapper)
{
    public async Task<IReadOnlyList<MaintenanceRequestSummaryResponse>> HandleAsync(Actor actor,
        MaintenanceBoardQuery query, CancellationToken cancellationToken)
    {
        var sortBy = MaintenanceRules.OneOf(query.SortBy, ["priority", "createdAt"], "sortBy") ?? "priority";
        var descending = (MaintenanceRules.OneOf(query.SortDirection, ["asc", "desc"], "sortDirection") ?? "asc") == "desc";
        var filter = new MaintenanceRequestFilter
        {
            OwnerId = actor.Role == AppRoles.Admin ? null : actor.UserId,
            MiniHouseId = query.MiniHouseId,
            Statuses = [MaintenanceRequestStatus.Pending],
            Priority = MaintenanceRules.OneOf(query.Priority, MaintenancePriority.Choices, "priority"),
        };
        var rows = await requestRepository.SearchAsync(filter, cancellationToken);

        // "priority asc" means the most urgent first; equal priorities keep first-come, first-served order.
        IEnumerable<MaintenanceRequestRow> sorted = sortBy == "priority"
            ? descending
                ? rows.OrderByDescending(r => MaintenancePriority.Rank(r.Priority)).ThenBy(r => r.CreatedAt)
                : rows.OrderBy(r => MaintenancePriority.Rank(r.Priority)).ThenBy(r => r.CreatedAt)
            : descending ? rows.OrderByDescending(r => r.CreatedAt) : rows.OrderBy(r => r.CreatedAt);
        return mapper.Map<List<MaintenanceRequestSummaryResponse>>(sorted);
    }
}
