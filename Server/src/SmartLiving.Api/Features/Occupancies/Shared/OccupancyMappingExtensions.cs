using SmartLiving.Domain.Entities;

namespace SmartLiving.Api.Features.Occupancies;

internal static class OccupancyMappingExtensions
{
    public static OccupancyResponse ToResponse(
        this Occupancy o,
        Room? room,
        MiniHouse? house,
        Resident? resident)
    {
        return new OccupancyResponse(
            o.Id,
            o.RoomId,
            room?.RoomCode,
            house?.Id ?? (room?.MiniHouseId ?? Guid.Empty),
            house?.Name,
            o.ResidentId,
            resident?.FullName,
            resident?.Phone,
            resident?.IdentityNo,
            o.CheckInDate,
            o.CheckOutDate,
            o.IsRepresentative,
            o.TempResidenceNote,
            o.TransferredFromId,
            o.Status,
            o.CreatedAt,
            o.UpdatedAt);
    }
}
