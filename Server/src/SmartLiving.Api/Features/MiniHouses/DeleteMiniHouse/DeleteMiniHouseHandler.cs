using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.MiniHouses;

/// <summary>
/// UC-14 Deactivate Mini-House. BR-12: refused while someone lives in or is assigned to a room, or a room has an Active
/// contract (a signed contract blocks it even before the resident moves in). A pending review is withdrawn. The change
/// is written to the audit log; history stays linked.
/// </summary>
public sealed class DeleteMiniHouseHandler(
    MiniHouseAccessService access,
    IRoomRepository roomRepository,
    IOccupancyRepository occupancyRepository,
    IContractRepository contractRepository,
    TimeProvider clock)
{
    public async Task HandleAsync(Guid id, Guid actorId, bool isAdmin, CancellationToken cancellationToken)
    {
        var house = await access.GetManagedHouseAsync(id, actorId, isAdmin, cancellationToken);
        if (house.Status == ActiveStatus.Inactive)
        {
            throw new BusinessException(ErrorKind.Conflict, "MINIHOUSE_ALREADY_INACTIVE", "Nhà trọ đã ngừng hoạt động.");
        }

        var counts = await roomRepository.CountByMiniHouseAsync([id], cancellationToken);
        if ((counts.TryGetValue(id, out var count) && count.Occupied > 0)
            || await occupancyRepository.HasCurrentForMiniHouseAsync(id, cancellationToken))
        {
            throw new BusinessException(
                ErrorKind.Conflict,
                "MINIHOUSE_HAS_OCCUPIED_ROOMS",
                "Không thể vô hiệu hóa toà nhà khi vẫn còn phòng đang có người ở hoặc đã xếp cho cư dân chờ nhận phòng.");
        }
        if (await contractRepository.HasActiveForMiniHouseAsync(id, cancellationToken))
        {
            throw new BusinessException(
                ErrorKind.Conflict,
                "MINIHOUSE_HAS_ACTIVE_CONTRACTS",
                "Không thể vô hiệu hóa toà nhà khi vẫn còn hợp đồng thuê đang hiệu lực. Hãy chấm dứt hoặc thanh lý hợp đồng trước.");
        }

        var now = clock.GetUtcNow().UtcDateTime;
        house.Deactivate(now);
        await access.AuditAsync(actorId, MiniHouseAuditAction.Deactivated, house, $"Ngừng hoạt động nhà trọ \"{house.Name}\"", now,
            cancellationToken);

        await access.SaveAsync(cancellationToken);
    }
}
