using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class MaintenanceTaskRepository(SmartLivingDbContext context)
    : GenericRepository<MaintenanceTask>(context), IMaintenanceTaskRepository
{
    public Task<MaintenanceTask?> GetByAssignmentAsync(Guid assignmentId, CancellationToken cancellationToken) =>
        Set.FirstOrDefaultAsync(t => t.AssignmentId == assignmentId, cancellationToken);

    public async Task<IReadOnlyList<MaintenanceTaskRow>> ListForTechnicianAsync(IReadOnlyCollection<Guid> technicianIds, DateTime finishedSince,
        CancellationToken cancellationToken)
    {
        var rows = await Project(Joined()
                .Where(x => technicianIds.Contains(x.Assignment.TechnicianId)
                            && (x.Assignment.Status == AssignmentStatus.Active
                                || (x.Assignment.Status == AssignmentStatus.Completed && x.Task.CompletedAt >= finishedSince))))
            .ToListAsync(cancellationToken);
        return rows.OrderByDescending(r => r.AssignedAt).ToList();
    }

    public Task<MaintenanceTaskRow?> GetRowAsync(Guid taskId, CancellationToken cancellationToken) =>
        Project(Joined().Where(x => x.Task.Id == taskId)).FirstOrDefaultAsync(cancellationToken);

    // Filters are applied before the projection: EF cannot translate a filter on a constructor-built record.
    private IQueryable<TaskJoin> Joined() =>
        from task in Set.AsNoTracking()
        join a in Context.MaintenanceAssignments on task.AssignmentId equals a.Id
        join r in Context.MaintenanceRequests on a.RequestId equals r.Id
        join room in Context.Rooms on r.RoomId equals room.Id
        join house in Context.MiniHouses on room.MiniHouseId equals house.Id
        join resident in Context.Residents on r.ResidentId equals resident.Id
        join owner in Context.Users on house.OwnerId equals owner.Id
        select new TaskJoin { Task = task, Assignment = a, Request = r, Room = room, House = house, Resident = resident, Owner = owner };

    private static IQueryable<MaintenanceTaskRow> Project(IQueryable<TaskJoin> query) =>
        query.Select(x => new MaintenanceTaskRow(x.Task.Id, x.Assignment.Id, x.Assignment.TechnicianId, x.Assignment.Status,
            x.Request.Id, x.Request.RequestNo, x.Request.Category, x.Request.Title, x.Request.Description, x.Request.Priority,
            x.Request.Status, x.Request.PreferredTime, x.Task.Progress, x.Room.Id, x.Room.RoomCode, x.Room.Floor, x.House.Id,
            x.House.Name, x.House.Address, x.House.Latitude, x.House.Longitude, x.Resident.FullName, x.Resident.Phone,
            x.Assignment.AssignedAt, x.Assignment.ScheduledAt, x.Assignment.Note, x.Task.Note, x.Task.Result,
            x.Task.FailureReason, x.Task.MaterialCost, x.Task.LaborCost, x.Task.StartedAt, x.Task.CompletedAt,
            x.Task.UpdatedAt, x.Assignment.QuoteRequired, x.Assignment.CostLimit,
            x.Assignment.DurationMinutes, x.Owner.DisplayName, x.Owner.Phone));

    private sealed class TaskJoin
    {
        public required MaintenanceTask Task { get; init; }
        public required MaintenanceAssignment Assignment { get; init; }
        public required MaintenanceRequest Request { get; init; }
        public required Room Room { get; init; }
        public required MiniHouse House { get; init; }
        public required Resident Resident { get; init; }
        public required User Owner { get; init; }
    }
}
