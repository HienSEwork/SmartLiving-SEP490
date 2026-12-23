using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class MaintenanceRequestRepository(SmartLivingDbContext context)
    : GenericRepository<MaintenanceRequest>(context), IMaintenanceRequestRepository
{
    public Task<string?> GetLastRequestNoAsync(string prefix, CancellationToken cancellationToken) =>
        Set.AsNoTracking()
            .Where(r => r.RequestNo.StartsWith(prefix))
            .OrderByDescending(r => r.RequestNo)
            .Select(r => r.RequestNo)
            .FirstOrDefaultAsync(cancellationToken);

    /// <summary>Running contracts whose holder still lives in the room: the holder answers and pays the room's repair costs.</summary>
    private IQueryable<RentalContract> PayerContracts =>
        Context.Contracts.AsNoTracking().Where(c => (c.Status == ContractStatus.Active || c.Status == ContractStatus.Renewed)
            && Context.Occupancies.Any(o => o.RoomId == c.RoomId && o.ResidentId == c.ResidentId && o.Status == OccupancyStatus.Active));

    public async Task<MaintenanceRequestScope?> GetScopeAsync(Guid requestId, CancellationToken cancellationToken)
    {
        var scope = await (from r in Set.AsNoTracking()
         join room in Context.Rooms on r.RoomId equals room.Id
         join house in Context.MiniHouses on room.MiniHouseId equals house.Id
         join resident in Context.Residents on r.ResidentId equals resident.Id
         join owner in Context.Users on house.OwnerId equals owner.Id
         where r.Id == requestId
         select new MaintenanceRequestScope(r.Id, room.Id, room.RoomCode, house.Id, house.Name, house.OwnerId,
             resident.Id, resident.FullName, resident.UserId, resident.Phone, owner.DisplayName, owner.Phone, null, null, null, null))
            .FirstOrDefaultAsync(cancellationToken);
        if (scope is null)
        {
            return null;
        }
        // A renewal leaves the old contract Renewed next to the new Active one: the newest running contract wins.
        var payer = await (from c in PayerContracts
                join holder in Context.Residents on c.ResidentId equals holder.Id
                where c.RoomId == scope.RoomId
                orderby c.Status == ContractStatus.Active descending, c.StartDate descending
                select new { c.Id, ResidentId = holder.Id, holder.UserId, holder.FullName })
            .FirstOrDefaultAsync(cancellationToken);
        return payer is null
            ? scope
            : scope with { PayerContractId = payer.Id, PayerResidentId = payer.ResidentId, PayerUserId = payer.UserId, PayerName = payer.FullName };
    }

    public async Task<IReadOnlyList<MaintenanceRequestRow>> SearchAsync(MaintenanceRequestFilter filter, CancellationToken cancellationToken)
    {
        var query =
            from r in Set.AsNoTracking()
            join room in Context.Rooms on r.RoomId equals room.Id
            join house in Context.MiniHouses on room.MiniHouseId equals house.Id
            join resident in Context.Residents on r.ResidentId equals resident.Id
            select new { r, room, house, resident };

        if (filter.OwnerId is { } ownerId)
        {
            query = query.Where(x => x.house.OwnerId == ownerId);
        }
        if (filter.ResidentUserId is { } residentUserId)
        {
            if (filter.IncludeRoomsPaid)
            {
                var payers = PayerContracts;
                query = query.Where(x => x.resident.UserId == residentUserId
                    || payers.Any(c => c.RoomId == x.room.Id && Context.Residents.Any(h => h.Id == c.ResidentId && h.UserId == residentUserId)));
            }
            else
            {
                query = query.Where(x => x.resident.UserId == residentUserId);
            }
        }
        if (filter.TechnicianIds is { } technicianIds)
        {
            query = query.Where(x => Context.MaintenanceAssignments.Any(a => a.RequestId == x.r.Id && technicianIds.Contains(a.TechnicianId)));
        }
        if (filter.TechnicianId is { } technicianId)
        {
            query = query.Where(x => Context.MaintenanceAssignments.Any(a => a.RequestId == x.r.Id && a.TechnicianId == technicianId));
        }
        if (filter.MiniHouseId is { } miniHouseId)
        {
            query = query.Where(x => x.house.Id == miniHouseId);
        }
        if (filter.RoomId is { } roomId)
        {
            query = query.Where(x => x.room.Id == roomId);
        }
        if (filter.Statuses is { Count: > 0 } statuses)
        {
            query = query.Where(x => statuses.Contains(x.r.Status));
        }
        if (filter.Priority is { } priority)
        {
            // Old Low requests count as normal (Medium) ones.
            query = priority == MaintenancePriority.Medium
                ? query.Where(x => x.r.Priority == MaintenancePriority.Medium || x.r.Priority == MaintenancePriority.Low)
                : query.Where(x => x.r.Priority == priority);
        }
        if (filter.Category is { } category)
        {
            // LIKE without wildcards: case-insensitive equality on both SQL Server and SQLite.
            var pattern = category.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("%", "\\%", StringComparison.Ordinal)
                .Replace("_", "\\_", StringComparison.Ordinal).Replace("[", "\\[", StringComparison.Ordinal);
            query = query.Where(x => EF.Functions.Like(x.r.Category, pattern, "\\"));
        }
        if (filter.CreatedFrom is { } from)
        {
            query = query.Where(x => x.r.CreatedAt >= from);
        }
        if (filter.CreatedBefore is { } before)
        {
            query = query.Where(x => x.r.CreatedAt < before);
        }

        var requests = await query
            .Select(x => new
            {
                x.r.Id, x.r.RequestNo, RoomId = x.room.Id, x.room.RoomCode, MiniHouseId = x.house.Id, MiniHouseName = x.house.Name,
                ResidentId = x.resident.Id, ResidentName = x.resident.FullName, x.r.Category, x.r.Title, x.r.Description,
                x.r.Priority, x.r.Status, x.r.PreferredTime, x.r.CreatedAt, x.r.UpdatedAt, x.r.CompletedAt, x.r.ClosedAt,
                ReportImageCount = Context.MaintenanceAttachments.Count(a => a.RequestId == x.r.Id && a.Stage == AttachmentStage.Report),
                HasPendingQuote = Context.Set<MaintenanceQuote>().Any(q => q.RequestId == x.r.Id && q.Status == QuoteStatus.Pending),
                ResidentShareDue = Context.Set<MaintenanceAssessment>()
                    .Where(a => a.RequestId == x.r.Id && (a.ShareStatus == ResidentShareStatus.Pending || a.ShareStatus == ResidentShareStatus.Unagreed))
                    .Select(a => (decimal?)a.ResidentShare).FirstOrDefault(),
                // BR-38: what the resident has to agree to (approved quote of the active assignment, or the assessment).
                QuoteConsent = Context.Set<MaintenanceQuote>()
                    .Where(q => q.RequestId == x.r.Id && q.Status == QuoteStatus.Approved
                                && Context.MaintenanceAssignments.Any(a => a.Id == q.AssignmentId && a.Status == AssignmentStatus.Active))
                    .OrderByDescending(q => q.DecidedAt)              // only the latest approved quote counts
                    .Select(q => q.ResidentConsent).FirstOrDefault(),
                ShareStatus = Context.Set<MaintenanceAssessment>().Where(a => a.RequestId == x.r.Id).Select(a => a.ShareStatus).FirstOrDefault(),
            })
            .ToListAsync(cancellationToken);
        if (requests.Count == 0)
        {
            return [];
        }

        // Latest assignment (and its task) of each request, loaded in one query instead of per row.
        var ids = requests.Select(r => r.Id).ToList();
        var assignments = await (
                from a in Context.MaintenanceAssignments.AsNoTracking()
                join t in Context.Technicians on a.TechnicianId equals t.Id
                join task in Context.MaintenanceTasks on a.Id equals task.AssignmentId into tasks
                from task in tasks.DefaultIfEmpty()
                where ids.Contains(a.RequestId)
                select new
                {
                    a.Id, a.RequestId, a.AssignedAt, a.ScheduledAt, a.TechnicianId, t.FullName,
                    Progress = task == null ? null : task.Progress,
                    Result = task == null ? null : task.Result,
                    FailureReason = task == null ? null : task.FailureReason,
                })
            .ToListAsync(cancellationToken);
        var latest = assignments
            .GroupBy(a => a.RequestId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(a => a.AssignedAt).First());

        // The latest approved quote of each assignment tells whether the repair still needs a date.
        var prices = (await Context.Set<MaintenanceQuote>().AsNoTracking()
                .Where(q => ids.Contains(q.RequestId) && q.Status == QuoteStatus.Approved)
                .ToListAsync(cancellationToken))
            .GroupBy(q => q.AssignmentId)
            .ToDictionary(g => g.Key, g => g.MaxBy(q => q.DecidedAt)!.ToApprovedPrice());

        return requests
            .OrderByDescending(r => r.CreatedAt)
            .Select(r =>
            {
                var a = latest.GetValueOrDefault(r.Id);
                return new MaintenanceRequestRow(r.Id, r.RequestNo, r.RoomId, r.RoomCode, r.MiniHouseId, r.MiniHouseName,
                    r.ResidentId, r.ResidentName, r.Category, r.Title, r.Description, r.Priority, r.Status, r.PreferredTime,
                    r.CreatedAt, r.UpdatedAt, r.CompletedAt, r.ClosedAt,
                    a?.TechnicianId, a?.FullName, a?.Progress, a?.Result, a?.FailureReason, r.ReportImageCount, r.HasPendingQuote, r.ResidentShareDue,
                    CostConsentOf(r.QuoteConsent, r.ShareStatus),
                    a is not null && MaintenanceVisit.NeedsRepairDate(a.Progress, a.ScheduledAt, prices.GetValueOrDefault(a.Id)));
            })
            .ToList();
    }

    /// <summary>
    /// BR-38 state for list badges: <c>WaitingResident</c> (the resident has to agree to a quote share or confirm the
    /// assessed cost), <c>ResidentDisagreed</c> (the owner has to answer a refusal), <c>Unagreed</c> (closed without the
    /// resident's agreement; the share is not billed), otherwise null.
    /// </summary>
    private static string? CostConsentOf(string? quoteConsent, string? shareStatus) =>
        shareStatus == ResidentShareStatus.Awaiting || quoteConsent == ResidentConsent.Pending ? "WaitingResident"
        : shareStatus == ResidentShareStatus.Disputed || quoteConsent == ResidentConsent.Disagreed ? "ResidentDisagreed"
        : shareStatus == ResidentShareStatus.Unagreed ? "Unagreed"
        : null;
}
