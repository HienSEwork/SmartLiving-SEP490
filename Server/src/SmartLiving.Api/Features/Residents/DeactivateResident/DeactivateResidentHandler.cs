using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.Residents;

/// <summary>
/// UC-24 Remove Resident: refused while the resident still has a room or an open contract (BR-17). The record is
/// marked Inactive so occupancy, billing and maintenance history stay readable.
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
        if (await context.Set<Occupancy>().AnyAsync(o => o.ResidentId == id
                && (o.Status == OccupancyStatus.Assigned || o.Status == OccupancyStatus.Active), cancellationToken))
        {
            throw new BusinessException(ErrorKind.Conflict, "RESIDENT_HAS_OCCUPANCY",
                "Cư dân vẫn đang được xếp phòng. Vui lòng làm thủ tục trả phòng hoặc huỷ xếp phòng trước.");
        }
        if (await context.Set<RentalContract>().AnyAsync(c => c.ResidentId == id
                && (c.Status == ContractStatus.Active || c.Status == ContractStatus.Draft), cancellationToken))
        {
            throw new BusinessException(ErrorKind.Conflict, "RESIDENT_HAS_CONTRACT",
                "Cư dân còn hợp đồng chưa kết thúc. Vui lòng chấm dứt hợp đồng trước.");
        }

        resident.Deactivate(residents.Now);
        await residents.SaveAsync(cancellationToken);
        return await residents.ToResponseAsync(resident, cancellationToken);
    }
}
