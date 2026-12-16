using AutoMapper;
using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.MiniHouses;

public sealed class ListMiniHousesHandler(
    SmartLivingDbContext context,
    IRoomRepository roomRepository,
    IMapper mapper)
{
    public async Task<IReadOnlyList<MiniHouseResponse>> HandleAsync(
        Guid? ownerId,
        string? city,
        string? district,
        string? search,
        string? status,
        Guid actorId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var query = context.Set<MiniHouse>().AsNoTracking();

        // BR-05: an owner only ever sees their own houses; an administrator may filter by owner.
        if (!isAdmin)
        {
            query = query.Where(h => h.OwnerId == actorId);
        }
        else if (ownerId.HasValue && ownerId.Value != Guid.Empty)
        {
            query = query.Where(h => h.OwnerId == ownerId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            var cleanStatus = status.Trim();
            query = query.Where(h => h.Status == cleanStatus || h.VerificationStatus == cleanStatus);
        }

        if (!string.IsNullOrWhiteSpace(city))
        {
            var cleanCity = Pattern(city);
            query = query.Where(h => h.City != null && EF.Functions.Like(h.City, cleanCity, "\\"));
        }

        if (!string.IsNullOrWhiteSpace(district))
        {
            var cleanDistrict = Pattern(district);
            query = query.Where(h => h.District != null && EF.Functions.Like(h.District, cleanDistrict, "\\"));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var cleanSearch = Pattern(search);
            query = query.Where(h => EF.Functions.Like(h.Name, cleanSearch, "\\") || EF.Functions.Like(h.Address, cleanSearch, "\\"));
        }

        var houses = await query
            .OrderByDescending(h => h.CreatedAt)
            .ToListAsync(cancellationToken);

        var houseIds = houses.Select(h => h.Id).ToList();
        var counts = await roomRepository.CountByMiniHouseAsync(houseIds, cancellationToken);

        return houses.Select(h => mapper.ToResponse(h, counts)).ToList();
    }

    /// <summary>A "contains" pattern in which %, _ and [ typed by the user are plain characters.</summary>
    private static string Pattern(string text) =>
        "%" + text.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_").Replace("[", "\\[") + "%";
}
