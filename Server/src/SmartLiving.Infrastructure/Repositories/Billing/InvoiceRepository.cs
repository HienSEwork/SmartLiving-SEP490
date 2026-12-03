using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class InvoiceRepository(SmartLivingDbContext context)
    : GenericRepository<Invoice>(context), IInvoiceRepository
{
    private static readonly string[] LivingStatuses = [OccupancyStatus.Assigned, OccupancyStatus.Active];

    public async Task<IReadOnlyList<InvoiceRow>> ListRowsAsync(BillingScope scope, InvoiceFilter filter, CancellationToken cancellationToken)
    {
        var query = Scoped(scope);
        if (!string.IsNullOrEmpty(filter.PeriodMonth))
        {
            query = query.Where(x => x.Invoice.PeriodMonth == filter.PeriodMonth);
        }
        if (filter.RoomId is { } roomId)
        {
            query = query.Where(x => x.Room.Id == roomId);
        }
        if (filter.MiniHouseId is { } houseId)
        {
            query = query.Where(x => x.House.Id == houseId);
        }
        if (!string.IsNullOrEmpty(filter.Status))
        {
            query = query.Where(x => x.Invoice.Status == filter.Status);
        }
        var rows = await Project(query).ToListAsync(cancellationToken);
        return rows.OrderByDescending(r => r.PeriodMonth).ThenBy(r => r.MiniHouseName).ThenBy(r => r.RoomCode).ToList();
    }

    public Task<InvoiceRow?> GetRowAsync(BillingScope scope, Guid id, CancellationToken cancellationToken) =>
        Project(Scoped(scope).Where(x => x.Invoice.Id == id)).FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<InvoiceLineRow>> ListLinesAsync(IReadOnlyCollection<Guid> invoiceIds, CancellationToken cancellationToken)
    {
        if (invoiceIds.Count == 0)
        {
            return [];
        }
        var lines = await (
                from item in Context.InvoiceItems.AsNoTracking()
                where invoiceIds.Contains(item.InvoiceId)
                join reading in Context.MeterReadings on item.MeterReadingId equals reading.Id into readings
                from reading in readings.DefaultIfEmpty()
                select new InvoiceLineRow(item.InvoiceId, item.ItemType, item.Description, item.Quantity, item.UnitPrice, item.Amount,
                    reading == null ? null : reading.RoomId,
                    reading == null ? null : reading.PeriodMonth,
                    reading == null ? null : reading.PreviousIndex,
                    reading == null ? null : reading.CurrentIndex))
            .ToListAsync(cancellationToken);
        return lines.OrderBy(l => l.InvoiceId).ThenBy(l => l.ItemType, StringComparer.Ordinal).ThenBy(l => l.Description, StringComparer.Ordinal).ToList();
    }

    public async Task<List<MeterReading>> ListUnbilledReadingsAsync(IReadOnlyCollection<Guid> roomIds, string toPeriod,
        CancellationToken cancellationToken) =>
        roomIds.Count == 0
            ? []
            : await Context.MeterReadings
                .Where(m => roomIds.Contains(m.RoomId) && !m.IsBilled && m.PeriodMonth.CompareTo(toPeriod) <= 0)
                .ToListAsync(cancellationToken);

    public async Task UnlockReadingsAsync(IReadOnlyCollection<Guid> readingIds, CancellationToken cancellationToken)
    {
        if (readingIds.Count == 0)
        {
            return;
        }
        foreach (var reading in await Context.MeterReadings.Where(m => readingIds.Contains(m.Id)).ToListAsync(cancellationToken))
        {
            Context.Entry(reading).Property(m => m.IsBilled).CurrentValue = false;
        }
    }

    public async Task<IReadOnlyList<Guid>> ListOccupantUserIdsAsync(Guid roomId, CancellationToken cancellationToken) =>
        await (from occupancy in Context.Occupancies.AsNoTracking()
               join resident in Context.Residents on occupancy.ResidentId equals resident.Id
               where occupancy.RoomId == roomId && LivingStatuses.Contains(occupancy.Status) && resident.UserId != null
               select resident.UserId!.Value)
            .Distinct()
            .ToListAsync(cancellationToken);

    public Task<string?> ChargingDuePeriodAsync(Guid invoiceId, CancellationToken cancellationToken) =>
        Context.MonthlyDues.AsNoTracking().Where(d => d.InvoiceId == invoiceId).Select(d => d.PeriodMonth).FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<BillingRoomRow>> ListBillingRoomsAsync(Guid ownerId, Guid? miniHouseId, Guid? roomId, string period,
        DateOnly periodStart, DateOnly periodEnd, CancellationToken cancellationToken)
    {
        var rooms = await (from room in Context.Rooms.AsNoTracking()
                           join house in Context.MiniHouses on room.MiniHouseId equals house.Id
                           where house.OwnerId == ownerId && house.Status == ActiveStatus.Active
                                 && (miniHouseId == null || house.Id == miniHouseId) && (roomId == null || room.Id == roomId)
                           select new { room.Id, room.RoomCode, HouseId = house.Id, HouseName = house.Name, room.ElectricMeterCode, room.WaterMeterCode })
            .ToListAsync(cancellationToken);
        if (rooms.Count == 0)
        {
            return [];
        }
        var ids = rooms.Select(r => r.Id).ToList();

        // Everyone who lived in these rooms during the period (still living there, or left within it).
        var stays = await (from occupancy in Context.Occupancies.AsNoTracking()
                           join resident in Context.Residents on occupancy.ResidentId equals resident.Id
                           where ids.Contains(occupancy.RoomId) && occupancy.CheckInDate <= periodEnd
                                 && (LivingStatuses.Contains(occupancy.Status)
                                     || (occupancy.CheckOutDate != null && occupancy.CheckOutDate >= periodStart))
                           select new
                           {
                               occupancy.Id, occupancy.RoomId, occupancy.Status, occupancy.IsRepresentative, occupancy.CheckOutDate,
                               occupancy.TransferredFromId, resident.FullName, resident.UserId,
                           })
            .ToListAsync(cancellationToken);

        // UC-42: the stays a resident of these rooms left by a transfer within the period.
        var fromIds = stays.Where(s => s.TransferredFromId != null).Select(s => s.TransferredFromId!.Value).ToList();
        var previous = fromIds.Count == 0
            ? []
            : await (from occupancy in Context.Occupancies.AsNoTracking()
                     join room in Context.Rooms on occupancy.RoomId equals room.Id
                     join resident in Context.Residents on occupancy.ResidentId equals resident.Id
                     where fromIds.Contains(occupancy.Id) && occupancy.Status == OccupancyStatus.Transferred
                           && occupancy.CheckOutDate >= periodStart && occupancy.CheckOutDate <= periodEnd
                     select new { occupancy.Id, occupancy.RoomId, room.RoomCode, room.MiniHouseId, resident.FullName })
                .ToListAsync(cancellationToken);
        var leftIds = stays.Where(s => s.Status == OccupancyStatus.Transferred).Select(s => s.Id).ToList();
        var movedOnIds = (leftIds.Count == 0
                ? []
                : await Context.Occupancies.AsNoTracking()
                    .Where(o => o.TransferredFromId != null && leftIds.Contains(o.TransferredFromId.Value))
                    .Select(o => o.TransferredFromId!.Value)
                    .ToListAsync(cancellationToken))
            .ToHashSet();

        var dueDays = await (from contract in Context.Contracts.AsNoTracking()
                             where ids.Contains(contract.RoomId)
                                   && (contract.Status == ContractStatus.Active || contract.Status == ContractStatus.Renewed)
                                   && contract.StartDate <= periodEnd && contract.EndDate >= periodStart
                             select new { contract.RoomId, contract.PaymentDueDay })
            .ToListAsync(cancellationToken);
        var bills = await Set.AsNoTracking()
            .Where(i => ids.Contains(i.RoomId) && i.PeriodMonth == period && i.Status != InvoiceStatus.Void)
            .Select(i => new { i.Id, i.RoomId, i.InvoiceNo })
            .ToListAsync(cancellationToken);

        return rooms
            .Select(r =>
            {
                var here = stays.Where(s => s.RoomId == r.Id).ToList();
                var living = here.Where(s => LivingStatuses.Contains(s.Status)).ToList();
                // The bill goes to the representative living there, else anyone living there, else whoever left last.
                var recipient = living.Find(s => s.IsRepresentative) ?? living.FirstOrDefault()
                                ?? here.OrderByDescending(s => s.CheckOutDate).FirstOrDefault();
                var bill = bills.Find(b => b.RoomId == r.Id);
                var transfersIn = previous
                    .Where(p => here.Any(s => s.TransferredFromId == p.Id) && p.RoomId != r.Id)
                    .Select(p => new TransferSource(p.RoomId, p.RoomCode, p.MiniHouseId, p.FullName))
                    .ToList();
                var transferredOut = here.Any(s => s.Status == OccupancyStatus.Transferred && movedOnIds.Contains(s.Id)
                                                   && s.CheckOutDate >= periodStart && s.CheckOutDate <= periodEnd);
                return new BillingRoomRow(r.Id, r.RoomCode, r.HouseId, r.HouseName, r.ElectricMeterCode, r.WaterMeterCode,
                    recipient?.Id, recipient?.FullName,
                    living.Where(s => s.UserId != null).Select(s => s.UserId!.Value).Distinct().ToList(),
                    dueDays.Find(d => d.RoomId == r.Id)?.PaymentDueDay, bill?.Id, bill?.InvoiceNo, transfersIn, transferredOut);
            })
            .OrderBy(r => r.MiniHouseName).ThenBy(r => r.RoomCode)
            .ToList();
    }

    // Filters are applied before the projection: EF cannot translate a filter on a constructor-built record.
    private IQueryable<InvoiceJoin> Scoped(BillingScope scope)
    {
        var query =
            from invoice in Set.AsNoTracking()
            join room in Context.Rooms on invoice.RoomId equals room.Id
            join house in Context.MiniHouses on room.MiniHouseId equals house.Id
            join occupancy in Context.Occupancies on invoice.OccupancyId equals occupancy.Id into occupancies
            from occupancy in occupancies.DefaultIfEmpty()
            join resident in Context.Residents on occupancy.ResidentId equals resident.Id into residents
            from resident in residents.DefaultIfEmpty()
            select new InvoiceJoin { Invoice = invoice, Room = room, House = house, Resident = resident };
        if (scope.OwnerId is { } ownerId)
        {
            return query.Where(x => x.House.OwnerId == ownerId);
        }
        if (scope.ResidentUserId is { } userId)
        {
            // BR-05: the bills addressed to the resident, and the bills of the room they live in now.
            return query.Where(x => (x.Resident != null && x.Resident.UserId == userId)
                                    || Context.Occupancies.Any(o => o.RoomId == x.Room.Id && LivingStatuses.Contains(o.Status)
                                        && Context.Residents.Any(r => r.Id == o.ResidentId && r.UserId == userId)));
        }
        return query.Where(_ => false);
    }

    private static IQueryable<InvoiceRow> Project(IQueryable<InvoiceJoin> query) =>
        query.Select(x => new InvoiceRow(x.Invoice.Id, x.Invoice.InvoiceNo, x.Room.Id, x.Room.RoomCode, x.House.Id, x.House.Name,
            x.House.OwnerId, x.Resident == null ? null : x.Resident.FullName, x.Invoice.PeriodMonth, x.Invoice.TotalAmount,
            x.Invoice.DueDate, x.Invoice.Status, x.Invoice.IssuedAt, x.Invoice.CreatedAt));

    private sealed class InvoiceJoin
    {
        public required Invoice Invoice { get; init; }
        public required Room Room { get; init; }
        public required MiniHouse House { get; init; }
        public Resident? Resident { get; init; }
    }
}
