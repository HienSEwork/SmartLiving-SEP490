using AutoMapper;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>UC-46 filter.</summary>
public sealed record MaintenanceRequestQuery(string? Status, string? Priority);

public sealed class ListMaintenanceRequestsHandler(IMaintenanceRequestRepository requestRepository, IMapper mapper)
{
    public async Task<IReadOnlyList<MaintenanceRequestSummaryResponse>> HandleAsync(Actor actor,
        MaintenanceRequestQuery query, CancellationToken cancellationToken)
    {
        var status = MaintenanceRules.OneOf(query.Status, MaintenanceRequestStatus.All, "status");
        var filter = new MaintenanceRequestFilter
        {
            Statuses = status is null ? null : [status],
            Priority = MaintenanceRules.OneOf(query.Priority, MaintenancePriority.All, "priority"),
        };
        filter = actor.Role switch
        {
            AppRoles.Resident => filter with { ResidentUserId = actor.UserId },
            AppRoles.Owner => filter with { OwnerId = actor.UserId },
            AppRoles.Admin => filter,
            _ => throw new BusinessException(ErrorKind.Forbidden, "FORBIDDEN", "You do not have permission to perform this action."),
        };
        var rows = await requestRepository.SearchAsync(filter, cancellationToken);
        var summaries = mapper.Map<List<MaintenanceRequestSummaryResponse>>(rows.OrderByDescending(r => r.UpdatedAt));
        // Quotes are between the owner and the technician; residents never learn that one is waiting.
        return actor.Role == AppRoles.Resident ? summaries.Select(s => s with { HasPendingQuote = false }).ToList() : summaries;
    }
}
