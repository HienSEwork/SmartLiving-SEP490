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
    /// <summary>Residents see only their own requests; technicians only the requests they were assigned to.</summary>
    public async Task<IReadOnlyList<MaintenanceHistoryItemResponse>> HandleAsync(Actor actor, CancellationToken cancellationToken)
    {
        if (actor.Role != AppRoles.Technician)
        {
            var own = await requestRepository.SearchAsync(new MaintenanceRequestFilter { ResidentUserId = actor.UserId }, cancellationToken);
            return mapper.Map<List<MaintenanceHistoryItemResponse>>(own);
        }

        var technician = await technicianRepository.GetByUserIdAsync(actor.UserId, cancellationToken);
        if (technician is null)
        {
            return [];
        }
        var items = mapper.Map<List<MaintenanceHistoryItemResponse>>(
            await requestRepository.SearchAsync(new MaintenanceRequestFilter { TechnicianId = technician.Id }, cancellationToken));

        // A technician sees the outcome of their own work only, not the later work of whoever replaced them.
        var result = new List<MaintenanceHistoryItemResponse>(items.Count);
        foreach (var item in items)
        {
            var own = (await assignmentRepository.ListForRequestAsync(item.Id, cancellationToken))
                .LastOrDefault(a => a.TechnicianId == technician.Id);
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
