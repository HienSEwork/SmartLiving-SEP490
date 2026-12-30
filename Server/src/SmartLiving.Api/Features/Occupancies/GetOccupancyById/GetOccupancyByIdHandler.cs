using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.Occupancies;

public sealed class GetOccupancyByIdHandler(SmartLivingDbContext context, OccupancyAccessService access)
{
    public async Task<OccupancyResponse> HandleAsync(
        Guid id,
        Guid actorId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var occupancy = await access.GetManagedOccupancyAsync(id, actorId, isAdmin, cancellationToken, readOnly: true);
        var (room, house) = await access.AuthorizeRoomAsync(occupancy.RoomId, actorId, isAdmin, cancellationToken, readOnly: true);
        var resident = await context.Set<Resident>().FirstOrDefaultAsync(r => r.Id == occupancy.ResidentId, cancellationToken);

        return occupancy.ToResponse(room, house, resident);
    }
}
