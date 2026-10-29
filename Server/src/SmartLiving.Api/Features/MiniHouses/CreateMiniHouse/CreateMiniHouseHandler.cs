using AutoMapper;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.MiniHouses;

public sealed class CreateMiniHouseHandler(
    IMiniHouseRepository miniHouseRepository,
    MiniHouseAccessService access,
    IMapper mapper,
    TimeProvider clock)
{
    public async Task<MiniHouseResponse> HandleAsync(CreateMiniHouseRequest request, Guid ownerId, CancellationToken cancellationToken)
    {
        if (ownerId == Guid.Empty)
        {
            throw new BusinessException(ErrorKind.Unauthorized, "UNAUTHORIZED", "Vui lòng đăng nhập để thực hiện thao tác.");
        }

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

        await access.EnsureUniqueNameAsync(ownerId, name, null, cancellationToken);

        var now = clock.GetUtcNow().UtcDateTime;
        var house = new MiniHouse(
            Guid.NewGuid(),
            ownerId,
            name,
            address,
            ward,
            district,
            city,
            request.Latitude,
            request.Longitude,
            description,
            now);

        await miniHouseRepository.AddAsync(house, cancellationToken);
        await access.SaveAsync(cancellationToken, name);

        return mapper.ToResponse(house, new Dictionary<Guid, RoomCount>());
    }
}
