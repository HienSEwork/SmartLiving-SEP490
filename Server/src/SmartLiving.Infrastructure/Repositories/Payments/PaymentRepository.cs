using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class PaymentRepository(SmartLivingDbContext context)
    : GenericRepository<Payment>(context), IPaymentRepository
{
    public async Task<IReadOnlyList<PaymentRow>> ListRowsAsync(PaymentScope scope, PaymentFilter filter, CancellationToken cancellationToken)
    {
        var query = Scoped(scope);
        if (filter.MonthlyDueId is { } dueId)
        {
            query = query.Where(x => x.Due.Id == dueId);
        }
        if (!string.IsNullOrEmpty(filter.PeriodMonth))
        {
            query = query.Where(x => x.Due.PeriodMonth == filter.PeriodMonth);
        }
        if (!string.IsNullOrEmpty(filter.Status))
        {
            query = query.Where(x => x.Payment.Status == filter.Status);
        }
        if (filter.MiniHouseId is { } miniHouseId)
        {
            query = query.Where(x => x.House.Id == miniHouseId);
        }
        var rows = await Project(query).ToListAsync(cancellationToken);
        return rows.OrderByDescending(r => r.PaidAt).ThenByDescending(r => r.CreatedAt).ToList();
    }

    public Task<PaymentRow?> GetRowAsync(PaymentScope scope, Guid id, CancellationToken cancellationToken) =>
        Project(Scoped(scope).Where(x => x.Payment.Id == id)).FirstOrDefaultAsync(cancellationToken);

    private IQueryable<PaymentJoin> Scoped(PaymentScope scope)
    {
        var query =
            from payment in Set.AsNoTracking()
            join due in Context.MonthlyDues on payment.MonthlyDueId equals due.Id
            join contract in Context.Contracts on due.ContractId equals contract.Id
            join room in Context.Rooms on contract.RoomId equals room.Id
            join house in Context.MiniHouses on room.MiniHouseId equals house.Id
            join resident in Context.Residents on contract.ResidentId equals resident.Id
            select new PaymentJoin { Payment = payment, Due = due, Room = room, House = house, Resident = resident };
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

    private IQueryable<PaymentRow> Project(IQueryable<PaymentJoin> query) =>
        query.Select(x => new PaymentRow(x.Payment.Id, x.Due.Id, x.Due.PeriodMonth, x.House.Id, x.House.Name,
            x.House.OwnerId, x.Room.RoomCode, x.Resident.FullName, x.Payment.Amount, x.Payment.Method, x.Payment.ReferenceCode,
            x.Payment.EvidenceUrl, x.Payment.PaidAt, x.Payment.Status, x.Payment.RecordedBy, x.Payment.ConfirmedAt,
            Context.Users.Where(u => u.Id == x.Payment.ConfirmedBy).Select(u => u.DisplayName).FirstOrDefault(), x.Payment.RejectReason,
            x.Payment.CreatedAt));

    private sealed class PaymentJoin
    {
        public required Payment Payment { get; init; }
        public required MonthlyDue Due { get; init; }
        public required Room Room { get; init; }
        public required MiniHouse House { get; init; }
        public required Resident Resident { get; init; }
    }
}
