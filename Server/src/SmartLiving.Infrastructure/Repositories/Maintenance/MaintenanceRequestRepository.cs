using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Constants;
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

    /// <summary>Holder of a running contract who lives in the room; <see cref="LivesThereSince"/> = check-in date of that stay.</summary>
    private sealed record RoomHead(Guid RoomId, Guid ContractId, Guid ResidentId, Guid? UserId, string FullName, DateOnly LivesThereSince);

    /// <summary>
    /// Room heads of the given rooms, the one who counts first: a renewal leaves the old contract Renewed next to the new
    /// Active one, so the newest running contract wins.
    /// </summary>
    private async Task<List<RoomHead>> ListRoomHeadsAsync(IReadOnlyCollection<Guid> roomIds, CancellationToken cancellationToken) =>
        await (from c in Context.Contracts.AsNoTracking()
                join holder in Context.Residents on c.ResidentId equals holder.Id
                join stay in Context.Occupancies on new { c.RoomId, c.ResidentId } equals new { stay.RoomId, stay.ResidentId }
                where roomIds.Contains(c.RoomId) && stay.Status == OccupancyStatus.Active
                      && (c.Status == ContractStatus.Active || c.Status == ContractStatus.Renewed)
                orderby c.Status == ContractStatus.Active descending, c.StartDate descending
                select new RoomHead(c.RoomId, c.Id, holder.Id, holder.UserId, holder.FullName, stay.CheckInDate))
            .ToListAsync(cancellationToken);

    /// <summary>
    /// The room head who answers and pays for a request: only someone who already lived in the room when it was sent, so a
    /// new tenant never sees nor pays for what was reported before they moved in.
    /// </summary>
    private static RoomHead? PayerOf(IEnumerable<RoomHead> heads, Guid roomId, DateTime createdAt) =>
        heads.FirstOrDefault(h => h.RoomId == roomId && h.LivesThereSince <= VietnamTime.DateOf(createdAt));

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
        var createdAt = await Set.AsNoTracking().Where(r => r.Id == requestId).Select(r => r.CreatedAt).FirstAsync(cancellationToken);
        var payer = PayerOf(await ListRoomHeadsAsync([scope.RoomId], cancellationToken), scope.RoomId, createdAt);
        return payer is null
            ? scope
            : scope with { PayerContractId = payer.ContractId, PayerResidentId = payer.ResidentId, PayerUserId = payer.UserId, PayerName = payer.FullName };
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
                // Every request of the rooms the user lives in; those they are not the room head of are left out below.
                query = query.Where(x => x.resident.UserId == residentUserId
                    || Context.Occupancies.Any(o => o.RoomId == x.room.Id && o.Status == OccupancyStatus.Active
                        && Context.Residents.Any(h => h.Id == o.ResidentId && h.UserId == residentUserId)));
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
                ResidentId = x.resident.Id, ResidentUserId = x.resident.UserId, ResidentName = x.resident.FullName, x.r.Category, x.r.Title, x.r.Description,
                x.r.Priority, x.r.Status, x.r.PreferredTime, x.r.CreatedAt, x.r.UpdatedAt, x.r.CompletedAt, x.r.ClosedAt,
                ReportImageCount = Context.MaintenanceAttachments.Count(a => a.RequestId == x.r.Id && a.Stage == AttachmentStage.Report),
                HasPendingQuote = Context.Set<MaintenanceQuote>().Any(q => q.RequestId == x.r.Id && q.Status == QuoteStatus.Pending),
                x.house.OwnerId,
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
        var answers = new HashSet<Guid>();
        if (filter is { ResidentUserId: { } userId, IncludeRoomsPaid: true })
        {
            var heads = await ListRoomHeadsAsync(requests.Select(r => r.RoomId).Distinct().ToList(), cancellationToken);
            answers = requests
                .Where(r => (PayerOf(heads, r.RoomId, r.CreatedAt) is { } head ? head.UserId : r.ResidentUserId) == userId)
                .Select(r => r.Id).ToHashSet();
            requests = requests.Where(r => r.ResidentUserId == userId || answers.Contains(r.Id)).ToList();
        }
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

        var debtors = await ListShareDebtorsAsync(
            requests.Where(r => r.ResidentShareDue is not null).ToDictionary(r => r.Id, r => r.OwnerId), cancellationToken);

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
                    a is not null && MaintenanceVisit.NeedsRepairDate(a.Progress, a.ScheduledAt, prices.GetValueOrDefault(a.Id)),
                    answers.Contains(r.Id),
                    r.ResidentShareDue is null ? null : debtors.GetValueOrDefault(r.Id) ?? r.ResidentName);
            })
            .ToList();
    }

    /// <summary>
    /// Who owes the open share of each request (request id → owner id given): the holder of the contract it is charged to,
    /// otherwise whoever agreed to it, also after moving out. A request missing from the result is owed by its reporter.
    /// </summary>
    private async Task<Dictionary<Guid, string>> ListShareDebtorsAsync(Dictionary<Guid, Guid> requestOwners, CancellationToken cancellationToken)
    {
        if (requestOwners.Count == 0)
        {
            return [];
        }
        var ids = requestOwners.Keys.ToList();
        var debtors = await (
                from a in Context.Set<MaintenanceAssessment>().AsNoTracking()
                join c in Context.Contracts on a.ContractId equals c.Id
                join holder in Context.Residents on c.ResidentId equals holder.Id
                where ids.Contains(a.RequestId)
                select new { a.RequestId, holder.FullName })
            .ToDictionaryAsync(x => x.RequestId, x => x.FullName, cancellationToken);
        // Closed without agreement (Unagreed) means nobody agreed to this amount, whatever was agreed before the repair.
        var agreed = await (
                from e in Context.Set<MaintenanceEvent>().AsNoTracking()
                join a in Context.Set<MaintenanceAssessment>() on e.RequestId equals a.RequestId
                join resident in Context.Residents on e.ActorUserId equals resident.UserId
                where ids.Contains(e.RequestId) && e.Action == MaintenanceEventAction.ResidentAgreed
                      && a.ContractId == null && a.ShareStatus == ResidentShareStatus.Pending
                select new { e.RequestId, e.CreatedAt, resident.OwnerId, resident.FullName })
            .ToListAsync(cancellationToken);
        foreach (var last in agreed.Where(x => x.OwnerId == requestOwners[x.RequestId]).GroupBy(x => x.RequestId)
                     .Select(g => g.MaxBy(x => x.CreatedAt)!))
        {
            debtors[last.RequestId] = last.FullName;
        }
        return debtors;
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
