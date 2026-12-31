using AutoMapper;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Maintenance;

public sealed class ListMyMaintenanceHistoryHandler(
    IMaintenanceRequestRepository requestRepository,
    IMaintenanceAssignmentRepository assignmentRepository,
    ITechnicianRepository technicianRepository,
    IMapper mapper)
{
    /// <summary>Residents see their own requests and those they pay for as room head; technicians only the requests they were assigned to.</summary>
    public async Task<IReadOnlyList<MaintenanceHistoryItemResponse>> HandleAsync(Actor actor, CancellationToken cancellationToken)
    {
        if (actor.Role != AppRoles.Technician)
        {
            // The same requests as the resident's list (UC-46): also those they answer and pay for as room head.
            var own = await requestRepository.SearchAsync(
                new MaintenanceRequestFilter { ResidentUserId = actor.UserId, IncludeRoomsPaid = true }, cancellationToken);
            return mapper.Map<List<MaintenanceHistoryItemResponse>>(own);
        }

        var mine = (await technicianRepository.ListByUserIdAsync(actor.UserId, cancellationToken)).Select(t => t.Id).ToHashSet();
        if (mine.Count == 0)
        {
            return [];
        }
        var items = mapper.Map<List<MaintenanceHistoryItemResponse>>(
            await requestRepository.SearchAsync(new MaintenanceRequestFilter { TechnicianIds = mine }, cancellationToken));

        // A technician sees the outcome of their own work only, not the later work of whoever replaced them.
        var result = new List<MaintenanceHistoryItemResponse>(items.Count);
        foreach (var item in items)
        {
            var own = (await assignmentRepository.ListForRequestAsync(item.Id, cancellationToken))
                .LastOrDefault(a => mine.Contains(a.TechnicianId));
            result.Add(own is null || item.TechnicianId == own.TechnicianId
                ? item
                : item with
                {
                    TechnicianId = own.TechnicianId, TechnicianName = own.TechnicianName, TaskProgress = own.TaskProgress,
                    Result = own.Result, FailureReason = own.FailureReason,
                });
        }
        return result;
    }
}
