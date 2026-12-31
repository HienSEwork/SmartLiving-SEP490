using Microsoft.EntityFrameworkCore;
using SmartLiving.Api.Common;
using SmartLiving.Api.Features.Notifications;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.ResidentPortal;

/// <summary>A resident record an owner linked, or asked to link, to the signed-in account.</summary>
public sealed record MyAccountLinkResponse(
    Guid ResidentId,
    string Status,
    string? OwnerName,
    string? MiniHouseName,
    string? RoomCode,
    string FullName,
    string MaskedIdentityNo,
    DateTime? RequestedAt);

/// <summary>
/// BR-05 / BR-09 consent: an owner can only propose linking a resident record to an app account. The account holder
/// sees who asked and for which room, then accepts (the account gets the tenancy, the owner the identity documents),
/// declines, or later removes the link. The owner is told of the answer.
/// </summary>
public sealed class AccountLinkService(
    SmartLivingDbContext context,
    INotificationService notifications,
    AuditTrail audit,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    public const string Pending = "Pending";
    public const string Linked = "Linked";
    private const string Reference = "ResidentAccountLink";
    private static readonly string[] CurrentStay = [OccupancyStatus.Assigned, OccupancyStatus.Active];

    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public async Task<IReadOnlyList<MyAccountLinkResponse>> ListAsync(Guid userId, CancellationToken cancellationToken)
    {
        var rows = await (
                from r in context.Set<Resident>().AsNoTracking()
                join owner in context.Set<User>().AsNoTracking() on r.OwnerId equals owner.Id
                where (r.PendingUserId == userId || r.UserId == userId) && r.Status == ActiveStatus.Active
                select new { Resident = r, OwnerName = owner.DisplayName })
            .ToListAsync(cancellationToken);
        var ids = rows.Select(r => r.Resident.Id).ToList();
        var stays = await (
                from o in context.Set<Occupancy>().AsNoTracking()
                join room in context.Set<Room>().AsNoTracking() on o.RoomId equals room.Id
                join house in context.Set<MiniHouse>().AsNoTracking() on room.MiniHouseId equals house.Id
                where ids.Contains(o.ResidentId) && CurrentStay.Contains(o.Status)
                select new { o.ResidentId, room.RoomCode, HouseName = house.Name })
            .ToListAsync(cancellationToken);
        return rows
            .Select(r =>
            {
                var stay = stays.Find(s => s.ResidentId == r.Resident.Id);
                return new MyAccountLinkResponse(r.Resident.Id, r.Resident.UserId == userId ? Linked : Pending, r.OwnerName,
                    stay?.HouseName, stay?.RoomCode, r.Resident.FullName, Mask(r.Resident.IdentityNo), r.Resident.LinkRequestedAt);
            })
            .OrderBy(r => r.Status == Pending ? 0 : 1).ThenByDescending(r => r.RequestedAt)
            .ToList();
    }

    public async Task<MyAccountLinkResponse> AcceptAsync(Guid residentId, Guid userId, CancellationToken cancellationToken)
    {
        var resident = await GetPendingAsync(residentId, userId, cancellationToken);
        resident.AcceptAccountLink(Now);
        await RecordAsync(ResidentHistory.LinkAccepted, residentId, userId, cancellationToken);
        await NotifyOwnerAsync(resident, "Cư dân đã đồng ý liên kết tài khoản",
            $"{resident.FullName} đã đồng ý liên kết tài khoản ứng dụng với hồ sơ cư dân.", cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return (await ListAsync(userId, cancellationToken)).First(l => l.ResidentId == residentId);
    }

    public async Task DeclineAsync(Guid residentId, Guid userId, CancellationToken cancellationToken)
    {
        var resident = await GetPendingAsync(residentId, userId, cancellationToken);
        resident.RemoveAccountLink(Now);
        await RecordAsync(ResidentHistory.LinkDeclined, residentId, userId, cancellationToken);
        await NotifyOwnerAsync(resident, "Cư dân từ chối liên kết tài khoản",
            $"Chủ tài khoản đã từ chối liên kết với hồ sơ cư dân {resident.FullName}. Hãy kiểm tra lại email tài khoản.",
            cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>The tenancy itself is untouched: only the account stops seeing it and the owner the documents.</summary>
    public async Task RemoveAsync(Guid residentId, Guid userId, CancellationToken cancellationToken)
    {
        var resident = await context.Set<Resident>().FirstOrDefaultAsync(r => r.Id == residentId && r.UserId == userId, cancellationToken)
            ?? throw new BusinessException(ErrorKind.NotFound, "ACCOUNT_LINK_NOT_FOUND", "Không tìm thấy liên kết tài khoản.");
        resident.RemoveAccountLink(Now);
        await RecordAsync(ResidentHistory.LinkRemoved, residentId, userId, cancellationToken);
        await NotifyOwnerAsync(resident, "Cư dân đã gỡ liên kết tài khoản",
            $"{resident.FullName} đã gỡ liên kết tài khoản ứng dụng khỏi hồ sơ cư dân.", cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<Resident> GetPendingAsync(Guid residentId, Guid userId, CancellationToken cancellationToken) =>
        await context.Set<Resident>().FirstOrDefaultAsync(r => r.Id == residentId && r.PendingUserId == userId
            && r.Status == ActiveStatus.Active, cancellationToken)
        ?? throw new BusinessException(ErrorKind.NotFound, "ACCOUNT_LINK_NOT_FOUND", "Không tìm thấy yêu cầu liên kết đang chờ.");

    private Task RecordAsync(string action, Guid residentId, Guid userId, CancellationToken cancellationToken) =>
        audit.AddAsync(action, ResidentHistory.EntityName, residentId, null, userId, cancellationToken);

    private Task NotifyOwnerAsync(Resident resident, string title, string content, CancellationToken cancellationToken) =>
        notifications.EnqueueSystemAsync(resident.OwnerId, title, content, Reference, resident.Id, cancellationToken);

    /// <summary>Only the last 4 digits, enough for the account holder to recognise their own record.</summary>
    private static string Mask(string identityNo) =>
        identityNo.Length <= 4 ? identityNo : new string('*', identityNo.Length - 4) + identityNo[^4..];
}
