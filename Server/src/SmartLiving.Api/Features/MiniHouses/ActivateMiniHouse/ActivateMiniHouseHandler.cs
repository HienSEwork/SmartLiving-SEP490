using AutoMapper;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.MiniHouses;

public sealed class ActivateMiniHouseHandler(
    MiniHouseAccessService access,
    IRoomRepository roomRepository,
    IMapper mapper,
    TimeProvider clock)
{
    public async Task<MiniHouseResponse> HandleAsync(Guid id, Guid actorId, bool isAdmin, CancellationToken cancellationToken)
    {
        var house = await access.GetManagedHouseAsync(id, actorId, isAdmin, cancellationToken);
        if (house.Status == ActiveStatus.Active)
        {
            throw new BusinessException(ErrorKind.Conflict, "MINIHOUSE_ALREADY_ACTIVE", "Nhà trọ đang hoạt động.");
        }

        house.Activate(clock.GetUtcNow().UtcDateTime);
        await access.SaveAsync(cancellationToken);

        var counts = await roomRepository.CountByMiniHouseAsync([house.Id], cancellationToken);
        return mapper.ToResponse(house, counts);
    }
}
