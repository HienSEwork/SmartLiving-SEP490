using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.MiniHouses;

public sealed class DeleteMiniHouseHandler(
    MiniHouseAccessService access,
    IRoomRepository roomRepository,
    TimeProvider clock)
{
    public async Task HandleAsync(Guid id, Guid actorId, bool isAdmin, CancellationToken cancellationToken)
    {
        var house = await access.GetManagedHouseAsync(id, actorId, isAdmin, cancellationToken);

        var counts = await roomRepository.CountByMiniHouseAsync([id], cancellationToken);
        if (counts.TryGetValue(id, out var count) && count.Occupied > 0)
        {
            throw new BusinessException(
                ErrorKind.Conflict,
                "MINIHOUSE_HAS_OCCUPIED_ROOMS",
                "Không thể vô hiệu hóa toà nhà khi vẫn còn phòng đang có người thuê hoặc lưu trú.");
        }

        var now = clock.GetUtcNow().UtcDateTime;
        house.Deactivate(now);

        await access.SaveAsync(cancellationToken);
    }
}
