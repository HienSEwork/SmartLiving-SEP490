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

    public static BusinessException RoomCapacityExceeded(int capacity) =>
        new(ErrorKind.Conflict, "ROOM_CAPACITY_EXCEEDED", $"Phòng đã đạt sức chứa tối đa ({capacity} người).", "roomId");

    public static BusinessException ResidentAlreadyActive(string residentName) =>
        new(ErrorKind.Conflict, "RESIDENT_ALREADY_ACTIVE", $"Cư dân '{residentName}' đang có phòng lưu trú hoạt động trên hệ thống.", "residentId");

    public static BusinessException RepresentativeAlreadyExists(string roomCode) =>
        new(ErrorKind.Conflict, "REPRESENTATIVE_ALREADY_EXISTS", $"Phòng {roomCode} đã có người đại diện lưu trú (BR-23).", "isRepresentative");
}
