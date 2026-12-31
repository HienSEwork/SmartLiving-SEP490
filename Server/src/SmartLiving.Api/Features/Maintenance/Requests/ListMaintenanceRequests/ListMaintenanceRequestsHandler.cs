using AutoMapper;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>UC-46 filter.</summary>
public sealed record MaintenanceRequestQuery(string? Status, string? Priority);

public sealed class ListMaintenanceRequestsHandler(IMaintenanceRequestRepository requestRepository,
    TechnicianScheduleService schedule, IMapper mapper)
{
    public async Task<IReadOnlyList<MaintenanceRequestSummaryResponse>> HandleAsync(Actor actor,
        MaintenanceRequestQuery query, CancellationToken cancellationToken)
    {
        var status = MaintenanceRules.OneOf(query.Status, MaintenanceRequestStatus.All, "status");
        var filter = new MaintenanceRequestFilter
        {
            Statuses = status is null ? null : [status],
            Priority = MaintenanceRules.OneOf(query.Priority, MaintenancePriority.Choices, "priority"),
        };
        filter = actor.Role switch
        {
            AppRoles.Resident => filter with { ResidentUserId = actor.UserId, IncludeRoomsPaid = true },
            AppRoles.Owner => filter with { OwnerId = actor.UserId },
            AppRoles.Admin => filter,
            _ => throw new BusinessException(ErrorKind.Forbidden, "FORBIDDEN", "You do not have permission to perform this action."),
        };
        var rows = await requestRepository.SearchAsync(filter, cancellationToken);
        var summaries = mapper.Map<List<MaintenanceRequestSummaryResponse>>(rows.OrderByDescending(r => r.UpdatedAt));
        // Quotes are between the owner and the technician; residents never learn that one is waiting.
        if (actor.Role == AppRoles.Resident)
        {
            return summaries.Select(s => s with { HasPendingQuote = false, ShareDebtorName = null }).ToList();
        }
        // "Trùng lịch": the technician accepted other work at that time, so the owner must rearrange this one.
        var assigned = summaries.Where(s => s.Status == MaintenanceRequestStatus.Assigned).Select(s => s.Id).ToList();
        var clashes = await schedule.FindClashesAsync(assigned, cancellationToken);
        return summaries.Select(s => clashes.Contains(s.Id) ? s with { ScheduleConflict = true } : s).ToList();
    }
}
