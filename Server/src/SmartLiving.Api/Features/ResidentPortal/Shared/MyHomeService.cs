using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.ResidentPortal;

/// <summary>
/// What a signed-in resident may see (BR-05): only data of the resident records linked to their account, of the rooms
/// they have lived in and of their own contracts.
/// </summary>
public sealed class MyHomeService(SmartLivingDbContext context)
{
    private static readonly string[] CurrentStay = [OccupancyStatus.Assigned, OccupancyStatus.Active];

    private Task<List<Resident>> GetResidentsAsync(Guid userId, CancellationToken cancellationToken) =>
        context.Set<Resident>().AsNoTracking().Where(r => r.UserId == userId).ToListAsync(cancellationToken);

    public async Task<MyHomeResponse> GetHomeAsync(Guid userId, CancellationToken cancellationToken)
    {
        var residents = await GetResidentsAsync(userId, cancellationToken);
        var active = residents.FirstOrDefault(r => r.Status == ActiveStatus.Active) ?? residents.FirstOrDefault();
        if (active is null)
        {
            return new MyHomeResponse(string.Empty, null, null, null, null, null, false, null, null, null, null, null, 0, 0, 0, null);
        }
        var ids = residents.Select(r => r.Id).ToList();

        var stay = await (
                from o in context.Set<Occupancy>().AsNoTracking()
                join room in context.Set<Room>().AsNoTracking() on o.RoomId equals room.Id
                join house in context.Set<MiniHouse>().AsNoTracking() on room.MiniHouseId equals house.Id
                where ids.Contains(o.ResidentId) && CurrentStay.Contains(o.Status)
                orderby o.Status == OccupancyStatus.Active ? 0 : 1, o.CheckInDate
                select new { room.RoomCode, HouseName = house.Name, house.Address, o.Status, o.CheckInDate, o.IsRepresentative })
            .FirstOrDefaultAsync(cancellationToken);
        var last = stay is not null ? null : await (
                from o in context.Set<Occupancy>().AsNoTracking()
                join room in context.Set<Room>().AsNoTracking() on o.RoomId equals room.Id
                join house in context.Set<MiniHouse>().AsNoTracking() on room.MiniHouseId equals house.Id
                where ids.Contains(o.ResidentId) && o.Status == OccupancyStatus.CheckedOut
                orderby o.CheckOutDate descending
                select new { room.RoomCode, HouseName = house.Name, o.CheckOutDate })
            .FirstOrDefaultAsync(cancellationToken);
        var contract = await context.Set<RentalContract>().AsNoTracking()
            .Where(c => ids.Contains(c.ResidentId)
                && (c.Status == ContractStatus.Active || c.Status == ContractStatus.Draft || c.Status == ContractStatus.Expired))
            .OrderBy(c => c.Status == ContractStatus.Active ? 0 : c.Status == ContractStatus.Expired ? 1 : 2).ThenByDescending(c => c.StartDate)
            .FirstOrDefaultAsync(cancellationToken);

        var contractIds = await context.Set<RentalContract>().AsNoTracking().Where(c => ids.Contains(c.ResidentId))
            .Select(c => c.Id).ToListAsync(cancellationToken);
        var owing = await context.Set<MonthlyDue>().AsNoTracking()
            .Where(d => contractIds.Contains(d.ContractId)
                && (d.Status == MonthlyDueStatus.Unpaid || d.Status == MonthlyDueStatus.PartiallyPaid || d.Status == MonthlyDueStatus.Overdue))
            .Select(d => new { d.TotalAmount, d.PaidAmount, d.DueDate, d.Status })
            .ToListAsync(cancellationToken);

        return new MyHomeResponse(active.FullName, stay?.RoomCode, stay?.HouseName, stay?.Address, stay?.Status, stay?.CheckInDate,
            stay?.IsRepresentative ?? false, contract?.ContractNo, contract?.Status, contract?.EndDate, contract?.MonthlyRent,
            contract?.DepositAmount, owing.Count, owing.Count(d => d.Status == MonthlyDueStatus.Overdue),
            owing.Sum(d => d.TotalAmount - d.PaidAmount), owing.Count == 0 ? null : owing.Min(d => d.DueDate),
            last?.RoomCode, last?.HouseName, last?.CheckOutDate);
    }

    public async Task<IReadOnlyList<MyDueResponse>> ListDuesAsync(Guid userId, CancellationToken cancellationToken)
    {
        var ids = (await GetResidentsAsync(userId, cancellationToken)).Select(r => r.Id).ToList();
        var dues = await (
                from d in context.Set<MonthlyDue>().AsNoTracking()
                join c in context.Set<RentalContract>().AsNoTracking() on d.ContractId equals c.Id
                join room in context.Set<Room>().AsNoTracking() on c.RoomId equals room.Id
                where ids.Contains(c.ResidentId) && d.Status != MonthlyDueStatus.Cancelled
                orderby d.PeriodMonth descending
                select new { Due = d, c.ContractNo, room.RoomCode })
            .ToListAsync(cancellationToken);
        var dueIds = dues.Select(x => x.Due.Id).ToList();
        var payments = await context.Set<Payment>().AsNoTracking()
            .Where(p => dueIds.Contains(p.MonthlyDueId)).OrderByDescending(p => p.PaidAt).ToListAsync(cancellationToken);

        return dues.Select(x => new MyDueResponse(x.Due.Id, x.Due.PeriodMonth, x.RoomCode, x.ContractNo, x.Due.RentAmount,
            x.Due.UtilityAmount, x.Due.OtherAmount, x.Due.TotalAmount, x.Due.PaidAmount, x.Due.TotalAmount - x.Due.PaidAmount,
            x.Due.DueDate, x.Due.Status,
            payments.Where(p => p.MonthlyDueId == x.Due.Id)
                .Select(p => new MyPaymentResponse(p.Id, p.Amount, p.Method, p.ReferenceCode, p.PaidAt, p.Status)).ToList())).ToList();
    }

    public async Task<MyUtilitiesResponse> GetUtilitiesAsync(Guid userId, CancellationToken cancellationToken)
    {
        var ids = (await GetResidentsAsync(userId, cancellationToken)).Select(r => r.Id).ToList();
        // BR-05: only the months the resident lived in each room; a later tenant's readings and bills stay private.
        var stays = await context.Set<Occupancy>().AsNoTracking()
            .Where(o => ids.Contains(o.ResidentId) && o.Status != OccupancyStatus.Assigned)
            .Select(o => new { o.Id, o.RoomId, o.CheckInDate, o.CheckOutDate })
            .ToListAsync(cancellationToken);
        var stayIds = stays.Select(s => s.Id).ToHashSet();
        var roomIds = stays.Select(s => s.RoomId).Distinct().ToList();
        bool LivedThere(Guid roomId, string period)
        {
            var start = DateOnly.ParseExact(period + "-01", "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            var end = start.AddMonths(1).AddDays(-1);
            return stays.Any(s => s.RoomId == roomId && s.CheckInDate <= end && (s.CheckOutDate == null || s.CheckOutDate >= start));
        }
        var codes = await context.Set<Room>().AsNoTracking().Where(r => roomIds.Contains(r.Id))
            .ToDictionaryAsync(r => r.Id, r => r.RoomCode, cancellationToken);

        var readings = (await context.Set<MeterReading>().AsNoTracking()
                .Where(m => roomIds.Contains(m.RoomId) && m.ReadingKind == ReadingKind.Periodic)
                .OrderByDescending(m => m.PeriodMonth).ThenBy(m => m.UtilityType).ToListAsync(cancellationToken))
            .Where(m => LivedThere(m.RoomId, m.PeriodMonth)).ToList();
        var invoices = (await context.Set<Invoice>().AsNoTracking()
                .Where(i => roomIds.Contains(i.RoomId) && (i.Status == InvoiceStatus.Issued || i.Status == InvoiceStatus.Paid))
                .OrderByDescending(i => i.PeriodMonth).ToListAsync(cancellationToken))
            .Where(i => (i.OccupancyId is { } occupancyId && stayIds.Contains(occupancyId)) || LivedThere(i.RoomId, i.PeriodMonth))
            .ToList();
        var invoiceIds = invoices.Select(i => i.Id).ToList();
        var items = await context.Set<InvoiceItem>().AsNoTracking().Where(i => invoiceIds.Contains(i.InvoiceId)).ToListAsync(cancellationToken);

        return new MyUtilitiesResponse(
            readings.Select(m => new MyMeterReadingResponse(m.Id, codes.GetValueOrDefault(m.RoomId, string.Empty), m.UtilityType,
                m.PeriodMonth, m.PreviousIndex, m.CurrentIndex, m.Consumption)).ToList(),
            invoices.Select(i => new MyInvoiceResponse(i.Id, i.InvoiceNo, codes.GetValueOrDefault(i.RoomId, string.Empty),
                i.PeriodMonth, i.TotalAmount, i.DueDate, i.Status,
                items.Where(x => x.InvoiceId == i.Id)
                    .Select(x => new MyInvoiceItemResponse(x.ItemType, x.Description, x.Quantity, x.UnitPrice, x.Amount)).ToList())).ToList());
    }
}
