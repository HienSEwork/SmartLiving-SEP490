using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.Occupancies;

public sealed class CancelOccupancyHandler(
    SmartLivingDbContext context,
    OccupancyAccessService access,
    TimeProvider clock)
{
    public async Task HandleAsync(
        Guid occupancyId,
        Guid actorId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var occupancy = await access.GetManagedOccupancyAsync(occupancyId, actorId, isAdmin, cancellationToken);

        if (occupancy.Status != OccupancyStatus.Assigned)
        {
            throw new BusinessException(
                ErrorKind.Conflict,
                "CANNOT_CANCEL_OCCUPANCY",
                $"Chỉ có thể hủy đăng ký lưu trú ở trạng thái 'Assigned'. Trạng thái hiện tại: '{occupancy.Status}'.");
        }

        // The resident was added for this room only; without it they no longer rent here.
        var resident = await context.Set<Resident>().FirstOrDefaultAsync(r => r.Id == occupancy.ResidentId, cancellationToken);
        resident?.Deactivate(clock.GetUtcNow().UtcDateTime);

        context.Set<Occupancy>().Remove(occupancy);
        await access.SaveAsync(cancellationToken);
    }
}
