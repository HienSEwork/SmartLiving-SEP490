using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Residents;

/// <summary>
/// UC-24 Remove Resident (BR-17). A resident who has moved in leaves through check-out, which ends the record; one
/// still waiting for the room is removed here together with the waiting assignment. Refused while a contract is open.
/// The record is marked Inactive so occupancy, billing and maintenance history stay readable.
/// </summary>
public sealed class DeactivateResidentHandler(ResidentService residents, SmartLivingDbContext context, IOccupancyRepository occupancies)
{
    public async Task<ResidentResponse> HandleAsync(Guid id, Guid ownerId, CancellationToken cancellationToken)
    {
        var resident = await residents.GetManagedAsync(id, ownerId, cancellationToken);
        if (resident.Status != ActiveStatus.Active)
        {
            throw new BusinessException(ErrorKind.Conflict, "RESIDENT_ALREADY_INACTIVE", "Cư dân này đã ngưng hoạt động.");
        }
        if (await context.Set<Occupancy>().AnyAsync(o => o.ResidentId == id && o.Status == OccupancyStatus.Active, cancellationToken))
        {
            throw new BusinessException(ErrorKind.Conflict, "RESIDENT_HAS_OCCUPANCY",
                "Cư dân đang ở phòng. Vui lòng làm thủ tục trả phòng; hồ sơ sẽ tự ngưng hoạt động sau khi trả phòng.");
        }
        if (await context.Set<RentalContract>().AnyAsync(c => c.ResidentId == id
                && (c.Status == ContractStatus.Active || c.Status == ContractStatus.Draft), cancellationToken))
        {
            throw new BusinessException(ErrorKind.Conflict, "RESIDENT_HAS_CONTRACT",
                "Cư dân còn hợp đồng chưa kết thúc. Vui lòng chấm dứt hợp đồng trước.");
        }

        var waiting = await context.Set<Occupancy>()
            .FirstOrDefaultAsync(o => o.ResidentId == id && o.Status == OccupancyStatus.Assigned, cancellationToken);
        // BR-23: the room this resident was to represent keeps a representative.
        var successor = waiting is { IsRepresentative: true }
            ? await occupancies.FindNextRepresentativeAsync(waiting.RoomId, waiting.Id, cancellationToken)
            : null;
        if (waiting is not null)
        {
            context.Set<Occupancy>().Remove(waiting);
        }
        resident.Deactivate(residents.Now);
        var place = waiting is null ? null : await residents.DescribeRoomAsync(waiting.RoomId, cancellationToken);
        await residents.RecordAsync(ResidentHistory.Removed, resident, place, cancellationToken);
        var roomCode = waiting is null ? null : (await context.Set<Room>().FirstAsync(r => r.Id == waiting.RoomId, cancellationToken)).RoomCode;
        if (waiting is not null)
        {
            // Same notice as cancelling the assignment on the occupancy screen (FE-06).
            await residents.TellAsync(resident, waiting.Id, $"Đã huỷ xếp phòng {roomCode}",
                $"Chủ trọ đã huỷ việc xếp bạn vào phòng {place}.", cancellationToken);
        }
        if (successor is not null)
        {
            var next = await context.Set<Resident>().FirstAsync(r => r.Id == successor.ResidentId, cancellationToken);
            await residents.RecordAsync(ResidentHistory.RepresentativeEnded, resident, $"{place} → {next.FullName}", cancellationToken);
            await residents.RecordAsync(ResidentHistory.RepresentativeGiven, next, place, cancellationToken);
            await residents.TellAsync(next, successor.Id, $"Bạn là người đại diện phòng {roomCode}",
                $"Chủ trọ ghi nhận bạn là người đại diện phòng {roomCode}. Hoá đơn điện nước của phòng sẽ ghi tên bạn.", cancellationToken);
        }
        await residents.SaveInOrderAsync(() => successor?.SetRepresentative(true, residents.Now), cancellationToken);
        return await residents.ToResponseAsync(resident, cancellationToken);
    }
}
