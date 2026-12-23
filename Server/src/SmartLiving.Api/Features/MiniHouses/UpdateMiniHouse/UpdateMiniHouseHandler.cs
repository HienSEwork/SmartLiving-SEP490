using AutoMapper;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.MiniHouses;

/// <summary>
/// UC-13 Update Mini-House. The file is frozen while it is under review; a verified house that moves to another address
/// goes back to Draft and needs a new review (BR-11).
/// </summary>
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
        MiniHouseAccessService.EnsureNotUnderReview(house);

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
        if (house.VerificationStatus == VerificationStatus.Verified && house.IsMovedBy(address, ward, city))
        {
            house.ResetVerification(now);
            await access.AuditAsync(actorId, MiniHouseAuditAction.VerificationReset, house,
                $"Đổi địa chỉ từ \"{FullAddress(house.Address, house.Ward, house.City)}\" sang \"{FullAddress(address, ward, city)}\", cần duyệt lại", now, cancellationToken);
        }
        house.UpdateDetails(
            name,
            address,
            ward,
            district,
            city,
            request.Latitude,
            request.Longitude,
            description,
            now);

        await access.SaveAsync(cancellationToken, name);

        var counts = await roomRepository.CountByMiniHouseAsync([house.Id], cancellationToken);
        return mapper.ToResponse(house, counts);
    }

    private static string FullAddress(params string?[] parts) => string.Join(", ", parts.Where(p => !string.IsNullOrEmpty(p)));
}
