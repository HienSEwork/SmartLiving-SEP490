using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.Occupancies;

/// <summary>Input validation rules for occupancy assignment, check-in, check-out and transfer (FE-06).</summary>
internal static class OccupancyValidation
{
    public static void ValidateDates(DateOnly checkInDate, DateOnly? checkOutDate)
    {
        if (checkOutDate.HasValue && checkOutDate.Value < checkInDate)
        {
            throw new BusinessException(
                ErrorKind.Validation,
                "INVALID_OCCUPANCY_DATES",
                "Ngày trả phòng (CheckOutDate) không được trước ngày nhận phòng (CheckInDate).",
                "checkOutDate");
        }
    }

    public static void ValidateNote(string? note)
    {
        if (Clean(note)?.Length > 300)
        {
            throw new BusinessException(
                ErrorKind.Validation,
                "NOTE_TOO_LONG",
                "Ghi chú tạm trú tối đa 300 ký tự.",
                "tempResidenceNote");
        }
    }

    public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>Nobody new moves into an inactive house or a room under repair (checked on assign, check-in and transfer).</summary>
    public static void EnsureOpenForArrival(Room room, MiniHouse house)
    {
        house.EnsureActive();
        if (room.Status == RoomStatus.Maintenance)
        {
            throw new BusinessException(ErrorKind.Conflict, "ROOM_UNDER_MAINTENANCE",
                $"Phòng {room.RoomCode} đang bảo trì, chưa thể xếp người vào ở.", "roomId");
        }
    }

    /// <summary>BR-20: moving in needs a contract of the room that is Active and in force on that day.</summary>
    public static BusinessException ContractNotInForce(string roomCode, DateOnly date) =>
        new(ErrorKind.Conflict, "CONTRACT_REQUIRED",
            $"Phòng {roomCode} chưa có hợp đồng thuê đang hiệu lực vào ngày {date:dd/MM/yyyy}. Vui lòng lập và kích hoạt hợp đồng trước.");

    public static BusinessException RoomCapacityExceeded(int capacity) =>
        new(ErrorKind.Conflict, "ROOM_CAPACITY_EXCEEDED", $"Phòng đã đạt sức chứa tối đa ({capacity} người).", "roomId");

    public static BusinessException ResidentAlreadyActive(string residentName) =>
        new(ErrorKind.Conflict, "RESIDENT_ALREADY_ACTIVE", $"Cư dân '{residentName}' đang có phòng lưu trú hoạt động trên hệ thống.", "residentId");

    public static BusinessException RepresentativeAlreadyExists(string roomCode) =>
        new(ErrorKind.Conflict, "REPRESENTATIVE_ALREADY_EXISTS", $"Phòng {roomCode} đã có người đại diện lưu trú (BR-23).", "isRepresentative");
}
