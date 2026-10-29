using Microsoft.EntityFrameworkCore;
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
        var rows = await (
                from contract in Context.Contracts.AsNoTracking()
                join room in Context.Rooms on contract.RoomId equals room.Id
                join house in Context.MiniHouses on room.MiniHouseId equals house.Id
                join resident in Context.Residents on contract.ResidentId equals resident.Id
                where house.OwnerId == ownerId
                      && (miniHouseId == null || house.Id == miniHouseId)
                      && contract.Status == ContractStatus.Active
                      && contract.StartDate <= periodEnd && contract.EndDate >= periodStart
                select new
                {
                    contract.Id, contract.ContractNo, HouseId = house.Id, HouseName = house.Name, room.RoomCode,
                    resident.FullName, resident.UserId, contract.MonthlyRent, contract.PaymentDueDay,
                    HasDue = Set.Any(d => d.ContractId == contract.Id && d.PeriodMonth == period),
                    Invoice = Context.Invoices
                        .Where(i => i.RoomId == room.Id && i.PeriodMonth == period
                                    && (i.Status == InvoiceStatus.Issued || i.Status == InvoiceStatus.Paid))
                        .Select(i => new { i.Id, i.TotalAmount })
                        .FirstOrDefault(),
                })
            .ToListAsync(cancellationToken);
        return rows
            .Select(r => new DueCandidateRow(r.Id, r.ContractNo, r.HouseId, r.HouseName, r.RoomCode, r.FullName, r.UserId,
                r.MonthlyRent, r.PaymentDueDay, r.HasDue, r.Invoice?.Id, r.Invoice?.TotalAmount))
            .OrderBy(r => r.MiniHouseName).ThenBy(r => r.RoomCode)
            .ToList();
    }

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
            x.Due.DueDate, x.Due.Status, x.Due.LastRemindedAt, x.Due.UpdatedAt));

    private sealed class DueJoin
    {
        public required MonthlyDue Due { get; init; }
        public required RentalContract Contract { get; init; }
        public required Room Room { get; init; }
        public required MiniHouse House { get; init; }
        public required Resident Resident { get; init; }
    }
}
