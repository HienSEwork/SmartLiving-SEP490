using Microsoft.EntityFrameworkCore;
using SmartLiving.Api.Features.Notifications;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Contracts;

/// <summary>
/// What happens to contracts as time passes (FE-22): an Active contract past its end date becomes Expired (it no longer
/// lets anyone move in, and a new contract of the room can be activated), and the owner and resident are reminded
/// once, <see cref="ReminderDays"/> days before the end, to renew or end it. Entries are written to the contract history
/// with no actor (done by the system).
/// </summary>
public sealed class ContractLifecycleService(
    SmartLivingDbContext context,
    IAuditLogRepository auditLogs,
    INotificationService notifications,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    public const int ReminderDays = 30;

    public async Task<(int Expired, int Reminded)> RunAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var today = VietnamTime.DateOf(now);
        var soon = today.AddDays(ReminderDays);

        var rows = await (
                from c in context.Set<RentalContract>()
                join room in context.Set<Room>() on c.RoomId equals room.Id
                join house in context.Set<MiniHouse>() on room.MiniHouseId equals house.Id
                join resident in context.Set<Resident>() on c.ResidentId equals resident.Id
                where c.Status == ContractStatus.Active && c.EndDate <= soon
                select new { Contract = c, room.RoomCode, house.OwnerId, ResidentUserId = resident.UserId })
            .ToListAsync(cancellationToken);
        if (rows.Count == 0)
        {
            return (0, 0);
        }

        var reminded = (await context.Set<AuditLog>().AsNoTracking()
                .Where(a => a.EntityName == ContractService.EntityName && a.Action == ContractAuditAction.ExpiryReminded)
                .Select(a => a.EntityId)
                .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var expired = 0;
        var remindedNow = 0;
        foreach (var row in rows)
        {
            var c = row.Contract;
            if (c.EndDate < today)
            {
                c.Expire(now);
                await RecordAsync(ContractAuditAction.Expired, c, $"Hết hạn ngày {c.EndDate:dd/MM/yyyy}, chưa gia hạn hoặc thanh lý.", now, cancellationToken);
                await NotifyAsync(row.OwnerId, row.ResidentUserId, c, "Hợp đồng thuê đã hết hạn",
                    $"Hợp đồng {c.ContractNo} phòng {row.RoomCode} đã hết hạn ngày {c.EndDate:dd/MM/yyyy}. "
                    + "Nếu cư dân vẫn ở, hãy gia hạn; nếu không, hãy làm thủ tục trả phòng và quyết toán.", cancellationToken);
                expired++;
            }
            else if (!reminded.Contains(c.Id.ToString()))
            {
                await RecordAsync(ContractAuditAction.ExpiryReminded, c, $"Nhắc hết hạn ngày {c.EndDate:dd/MM/yyyy}.", now, cancellationToken);
                await NotifyAsync(row.OwnerId, row.ResidentUserId, c, "Hợp đồng thuê sắp hết hạn",
                    $"Hợp đồng {c.ContractNo} phòng {row.RoomCode} hết hạn ngày {c.EndDate:dd/MM/yyyy}. "
                    + "Hãy thống nhất gia hạn hoặc thanh lý trước ngày này.", cancellationToken);
                remindedNow++;
            }
        }
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return (expired, remindedNow);
    }

    private Task RecordAsync(string action, RentalContract contract, string detail, DateTime now, CancellationToken cancellationToken) =>
        auditLogs.AddAsync(new AuditLog(Guid.NewGuid(), null, action, ContractService.EntityName, contract.Id.ToString(), detail,
            null, null, now), cancellationToken);

    private async Task NotifyAsync(Guid ownerId, Guid? residentUserId, RentalContract contract, string title, string content,
        CancellationToken cancellationToken)
    {
        await notifications.EnqueueSystemAsync(ownerId, title, content, ContractService.EntityName, contract.Id, cancellationToken);
        if (residentUserId is { } userId)
        {
            await notifications.EnqueueSystemAsync(userId, title, content, ContractService.EntityName, contract.Id, cancellationToken);
        }
    }
}
