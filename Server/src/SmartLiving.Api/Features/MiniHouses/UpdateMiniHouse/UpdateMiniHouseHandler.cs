using AutoMapper;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.MiniHouses;

public sealed class UpdateMiniHouseHandler(
    MiniHouseAccessService access,
    IRoomRepository roomRepository,
    IMapper mapper,
    TimeProvider clock)
{
    public async Task<MiniHouseResponse> HandleAsync(
        Guid id,
        UpdateMiniHouseRequest request,
        Guid actorId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var house = await access.GetManagedHouseAsync(id, actorId, isAdmin, cancellationToken);
        MiniHouseAccessService.EnsureDetailsEditable(house);

        MiniHouseValidation.Validate(
            request.Name,
            request.Address,
            request.Ward,
            request.District,
            request.City,
            request.Latitude,
            request.Longitude,
            request.Description);

        var name = request.Name.Trim();
        var address = request.Address.Trim();
        var ward = MiniHouseValidation.Clean(request.Ward);
        var district = MiniHouseValidation.Clean(request.District);
        var city = MiniHouseValidation.Clean(request.City);
        var description = MiniHouseValidation.Clean(request.Description);

        await access.EnsureUniqueNameAsync(house.OwnerId, name, house.Id, cancellationToken);

        var now = clock.GetUtcNow().UtcDateTime;
        var previousAddress = house.Address;
        var approvalLost = house.UpdateDetails(
            name,
            address,
            ward,
            district,
            city,
            request.Latitude,
            request.Longitude,
            description,
            now);
        if (approvalLost)
        {
            await access.AuditAsync(actorId, MiniHouseAuditAction.VerificationReset, house,
                $"Đổi địa chỉ từ \"{previousAddress}\" sang \"{address}\"", now, cancellationToken);
        }

        await access.SaveAsync(cancellationToken, name);

        var counts = await roomRepository.CountByMiniHouseAsync([house.Id], cancellationToken);
        return mapper.ToResponse(house, counts);
    }
}
