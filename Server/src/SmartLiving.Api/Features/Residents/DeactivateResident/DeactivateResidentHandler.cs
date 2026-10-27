using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.Residents;

/// <summary>
/// UC-24 Remove Resident (BR-17). A resident who has moved in leaves through check-out, which ends the record; one
/// still waiting for the room is removed here together with the waiting assignment. Refused while a contract is open.
/// The record is marked Inactive so occupancy, billing and maintenance history stay readable.
/// </summary>
public sealed class DeactivateResidentHandler(ResidentService residents, SmartLivingDbContext context)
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
            .Where(o => o.ResidentId == id && o.Status == OccupancyStatus.Assigned)
            .ToListAsync(cancellationToken);
        context.Set<Occupancy>().RemoveRange(waiting);
        resident.Deactivate(residents.Now);
        await residents.SaveAsync(cancellationToken);
        return await residents.ToResponseAsync(resident, cancellationToken);
    }
}
