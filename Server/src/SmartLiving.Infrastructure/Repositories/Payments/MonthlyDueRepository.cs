using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class MonthlyDueRepository(SmartLivingDbContext context)
    : GenericRepository<MonthlyDue>(context), IMonthlyDueRepository
{
    public async Task<IReadOnlyList<MonthlyDueRow>> ListRowsAsync(PaymentScope scope, MonthlyDueFilter filter, CancellationToken cancellationToken)
    {
        var query = Scoped(scope);
        if (!string.IsNullOrEmpty(filter.PeriodMonth))
        {
            query = query.Where(x => x.Due.PeriodMonth == filter.PeriodMonth);
        }
        if (!string.IsNullOrEmpty(filter.Status))
        {
            query = query.Where(x => x.Due.Status == filter.Status);
        }
        if (filter.MiniHouseId is { } miniHouseId)
        {
            query = query.Where(x => x.House.Id == miniHouseId);
        }
        var rows = await WithPendingAsync(await Project(query).ToListAsync(cancellationToken), cancellationToken);
        return rows.OrderByDescending(r => r.PeriodMonth).ThenBy(r => r.MiniHouseName).ThenBy(r => r.RoomCode).ToList();
    }

    public async Task<MonthlyDueRow?> GetRowAsync(PaymentScope scope, Guid id, CancellationToken cancellationToken)
    {
        var row = await Project(Scoped(scope).Where(x => x.Due.Id == id)).FirstOrDefaultAsync(cancellationToken);
        return row is null ? null : (await WithPendingAsync([row], cancellationToken))[0];
    }

    // Pending amounts are summed in memory: SQLite (tests) cannot SUM decimals, and the pending payments are few.
    private async Task<List<MonthlyDueRow>> WithPendingAsync(List<MonthlyDueRow> rows, CancellationToken cancellationToken)
    {
        if (rows.Count == 0)
        {
            return rows;
        }
        var ids = rows.Select(r => r.Id).ToList();
        var pending = (await Context.Payments.AsNoTracking()
                .Where(p => ids.Contains(p.MonthlyDueId) && p.Status == PaymentStatus.Pending)
                .Select(p => new { p.MonthlyDueId, p.Amount })
                .ToListAsync(cancellationToken))
            .GroupBy(p => p.MonthlyDueId)
            .ToDictionary(g => g.Key, g => g.Sum(p => p.Amount));
        return rows.Select(r => r with { PendingAmount = pending.GetValueOrDefault(r.Id) }).ToList();
    }

    public async Task<IReadOnlyList<MonthlyDue>> ListOpenAsync(PaymentScope scope, CancellationToken cancellationToken)
    {
        // Two steps: the scoped query is no-tracking, and EF would apply that to the whole query if it were nested.
        var ids = await Scoped(scope)
            .Where(x => x.Due.Status == MonthlyDueStatus.Unpaid || x.Due.Status == MonthlyDueStatus.PartiallyPaid
                        || x.Due.Status == MonthlyDueStatus.Overdue)
            .Select(x => x.Due.Id)
            .ToListAsync(cancellationToken);
        return ids.Count == 0 ? [] : await Set.Where(d => ids.Contains(d.Id)).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DueCandidateRow>> ListCandidatesAsync(Guid ownerId, Guid? miniHouseId, string period,
        DateOnly periodStart, DateOnly periodEnd, CancellationToken cancellationToken)
    {
        // A contract that already ended (expired, or terminated after the resident moved in) is still billed for the
        // days it was in force, so the last months can be charged after check-out (BR-48 keeps one due per period).
        var periodStartAt = periodStart.ToDateTime(TimeOnly.MinValue);
        var rows = await (
                from contract in Context.Contracts.AsNoTracking()
                join room in Context.Rooms on contract.RoomId equals room.Id
                join house in Context.MiniHouses on room.MiniHouseId equals house.Id
                join resident in Context.Residents on contract.ResidentId equals resident.Id
                where house.OwnerId == ownerId
                      && (miniHouseId == null || house.Id == miniHouseId)
                      && (contract.Status == ContractStatus.Active || contract.Status == ContractStatus.Expired || contract.Status == ContractStatus.Renewed
                          || (contract.Status == ContractStatus.Terminated && contract.TerminatedAt >= periodStartAt
                              && Context.Occupancies.Any(o => o.RoomId == contract.RoomId && o.ResidentId == contract.ResidentId
                                  && o.Status != OccupancyStatus.Assigned && o.CheckInDate <= periodEnd)))
                      && contract.StartDate <= periodEnd && contract.EndDate >= periodStart
                select new
                {
                    contract.Id, contract.ContractNo, HouseId = house.Id, HouseName = house.Name, RoomId = room.Id, room.RoomCode,
                    resident.FullName, resident.UserId, contract.MonthlyRent, contract.PaymentDueDay, contract.StartDate,
                    TerminatedAt = contract.Status == ContractStatus.Terminated && contract.TerminatedAt != null ? (DateTime?)contract.TerminatedAt : null,
                    // The holder's move-out under this contract: one ended after they left is not charged past it. A holder
                    // who still lives there (the contract went to a roommate) pays until the day it ended.
                    LeftOn = Context.Occupancies.Any(o => o.RoomId == contract.RoomId && o.ResidentId == contract.ResidentId && o.Status == OccupancyStatus.Active)
                        ? null
                        : Context.Occupancies
                            .Where(o => o.RoomId == contract.RoomId && o.ResidentId == contract.ResidentId && o.CheckOutDate >= contract.StartDate)
                            .Max(o => o.CheckOutDate),
                    ContractEndDate = contract.EndDate,
                    Due = Set.Where(d => d.ContractId == contract.Id && d.PeriodMonth == period)
                        .Select(d => new { d.Id, d.Status, HasBill = d.InvoiceId != null })
                        .FirstOrDefault(),
                    // An issued bill no due charges yet; a bill already charged by a due is never charged again.
                    Invoice = Context.Invoices
                        .Where(i => i.RoomId == room.Id && i.PeriodMonth == period
                                    && (i.Status == InvoiceStatus.Issued || i.Status == InvoiceStatus.Paid)
                                    && !Set.Any(d => d.InvoiceId == i.Id))
                        .Select(i => new { i.Id, i.InvoiceNo, i.TotalAmount })
                        .FirstOrDefault(),
                })
            .ToListAsync(cancellationToken);
        // A terminated contract ends on the termination day, or on the day its holder moved out if that was earlier.
        DateOnly EndOf(DateTime? terminatedAt, DateOnly? leftOn, DateOnly endDate)
        {
            if (terminatedAt is not { } at)
            {
                return endDate;
            }
            var end = VietnamTime.DateOf(at);
            if (leftOn is { } left && left < end) end = left;
            return end < endDate ? end : endDate;
        }
        return rows
            .Where(r => EndOf(r.TerminatedAt, r.LeftOn, r.ContractEndDate) >= periodStart)
            .Select(r => new DueCandidateRow(r.Id, r.ContractNo, r.HouseId, r.HouseName, r.RoomId, r.RoomCode, r.FullName, r.UserId,
                r.MonthlyRent, r.PaymentDueDay, r.StartDate, EndOf(r.TerminatedAt, r.LeftOn, r.ContractEndDate), r.Due?.Id, r.Due?.Status, r.Due?.HasBill ?? false,
                r.Invoice?.Id, r.Invoice?.InvoiceNo, r.Invoice?.TotalAmount))
            .OrderBy(r => r.MiniHouseName).ThenBy(r => r.RoomCode)
            // In a month the contract changed hands, the room's one utility bill goes to whoever holds it at the end.
            .ThenByDescending(r => r.ContractStart)
            .ToList();
    }

    public async Task<IReadOnlyList<DueUtilityLineRow>> ListUtilityLinesAsync(Guid dueId, CancellationToken cancellationToken)
    {
        var lines = await (
                from due in Set.AsNoTracking()
                where due.Id == dueId
                join item in Context.InvoiceItems on due.InvoiceId equals (Guid?)item.InvoiceId
                join reading in Context.MeterReadings on item.MeterReadingId equals reading.Id into readings
                from reading in readings.DefaultIfEmpty()
                select new DueUtilityLineRow(item.ItemType, item.Description, item.Quantity, item.UnitPrice, item.Amount,
                    reading == null ? null : reading.PeriodMonth,
                    reading == null ? null : reading.PreviousIndex,
                    reading == null ? null : reading.CurrentIndex))
            .ToListAsync(cancellationToken);
        return lines.OrderBy(l => l.PeriodMonth).ThenBy(l => l.ItemType).ToList();
    }

    public Task<Invoice?> FindInvoiceAsync(Guid invoiceId, CancellationToken cancellationToken) =>
        Context.Invoices.FirstOrDefaultAsync(i => i.Id == invoiceId, cancellationToken);

    public async Task<IReadOnlyList<Guid>> ListOwnersWithOpenDuesAsync(CancellationToken cancellationToken) =>
        await (from due in Set.AsNoTracking()
               join contract in Context.Contracts on due.ContractId equals contract.Id
               join room in Context.Rooms on contract.RoomId equals room.Id
               join house in Context.MiniHouses on room.MiniHouseId equals house.Id
               where due.Status == MonthlyDueStatus.Unpaid || due.Status == MonthlyDueStatus.PartiallyPaid
                     || due.Status == MonthlyDueStatus.Overdue
               select house.OwnerId)
            .Distinct()
            .ToListAsync(cancellationToken);

    public Task<bool> IsActiveMiniHouseOfOwnerAsync(Guid ownerId, Guid miniHouseId, CancellationToken cancellationToken) =>
        Context.MiniHouses.AnyAsync(h => h.Id == miniHouseId && h.OwnerId == ownerId && h.Status == ActiveStatus.Active, cancellationToken);

    // Filters are applied before the projection: EF cannot translate a filter on a constructor-built record.
    private IQueryable<DueJoin> Scoped(PaymentScope scope)
    {
        var query =
            from due in Set.AsNoTracking()
            join contract in Context.Contracts on due.ContractId equals contract.Id
            join room in Context.Rooms on contract.RoomId equals room.Id
            join house in Context.MiniHouses on room.MiniHouseId equals house.Id
            join resident in Context.Residents on contract.ResidentId equals resident.Id
            select new DueJoin { Due = due, Contract = contract, Room = room, House = house, Resident = resident };
        if (scope.OwnerId is { } ownerId)
        {
            return query.Where(x => x.House.OwnerId == ownerId);
        }
        if (scope.ResidentUserId is { } userId)
        {
            return query.Where(x => x.Resident.UserId == userId);
        }
        return query.Where(_ => false);
    }

    private static IQueryable<MonthlyDueRow> Project(IQueryable<DueJoin> query) =>
        query.Select(x => new MonthlyDueRow(x.Due.Id, x.Contract.Id, x.Contract.ContractNo, x.House.Id, x.House.Name,
            x.House.OwnerId, x.Room.Id, x.Room.RoomCode, x.Resident.Id, x.Resident.FullName, x.Resident.UserId,
            x.Due.PeriodMonth, x.Due.RentAmount, x.Due.UtilityAmount, x.Due.OtherAmount,
            x.Due.TotalAmount, x.Due.PaidAmount,
            0m,
            x.Due.DueDate, x.Due.Status, x.Due.LastRemindedAt, x.Due.UpdatedAt, x.Contract.StartDate, x.Contract.EndDate));

    private sealed class DueJoin
    {
        public required MonthlyDue Due { get; init; }
        public required RentalContract Contract { get; init; }
        public required Room Room { get; init; }
        public required MiniHouse House { get; init; }
        public required Resident Resident { get; init; }
    }
}
