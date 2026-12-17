using SmartLiving.Api.Common;
using SmartLiving.Api.Features.Notifications;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.Occupancies;

/// <summary>
/// Writes the changes of a stay to the resident's history (<see cref="ResidentHistory"/>) and tells the people
/// concerned who have an account. Everything is saved with the caller's unit of work.
/// </summary>
public sealed class OccupancyHistoryService(AuditTrail audit, INotificationService notifications, SmartLivingDbContext context)
{
    private const string Reference = nameof(Occupancy);

    /// <summary>"B201 · Nhà trọ An Cư", plus what else is worth keeping.</summary>
    public static string Place(Room room, MiniHouse house, params string?[] more) =>
        string.Join(" · ", new[] { room.RoomCode, house.Name }.Concat(more.Where(m => !string.IsNullOrWhiteSpace(m))!));

    public Task RecordAsync(string action, Guid residentId, string? detail, Guid actorId, CancellationToken cancellationToken) =>
        audit.AddAsync(action, ResidentHistory.EntityName, residentId, detail, actorId, cancellationToken);

    /// <summary>BR-23: the representative changed. Either side can be missing (first one, or nobody left to take over).</summary>
    public async Task RepresentativeChangedAsync(Occupancy? from, Occupancy? to, Room room, MiniHouse house, Guid actorId,
        bool leaving, CancellationToken cancellationToken)
    {
        var successor = to is null ? null : await ResidentAsync(to, cancellationToken);
        if (from is not null)
        {
            var place = Place(room, house);
            await RecordAsync(ResidentHistory.RepresentativeEnded, from.ResidentId,
                successor is null ? place : $"{place} → {successor.FullName}", actorId, cancellationToken);
            // Someone who is leaving is told about the departure itself.
            if (successor is not null && !leaving)
            {
                await TellAsync(await ResidentAsync(from, cancellationToken), from.Id, $"Thay đổi người đại diện phòng {room.RoomCode}",
                    $"{successor.FullName} thay bạn làm người đại diện phòng {room.RoomCode}.", cancellationToken);
            }
        }
        if (to is not null && successor is not null)
        {
            await RecordAsync(ResidentHistory.RepresentativeGiven, to.ResidentId, Place(room, house), actorId, cancellationToken);
            await TellAsync(successor, to.Id, $"Bạn là người đại diện phòng {room.RoomCode}",
                $"Chủ trọ ghi nhận bạn là người đại diện phòng {room.RoomCode}. Hoá đơn điện nước của phòng sẽ ghi tên bạn.", cancellationToken);
        }
    }

    public Task TellAsync(Resident? resident, Guid occupancyId, string title, string content, CancellationToken cancellationToken) =>
        resident?.UserId is { } userId
            ? notifications.EnqueueSystemAsync(userId, title, content, Reference, occupancyId, cancellationToken)
            : Task.CompletedTask;

    private async Task<Resident?> ResidentAsync(Occupancy stay, CancellationToken cancellationToken) =>
        await context.Set<Resident>().FindAsync([stay.ResidentId], cancellationToken);
}
