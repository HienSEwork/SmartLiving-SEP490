using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.Occupancies;

/// <summary>Input validation rules for occupancy assignment, check-in, check-out and transfer (FE-06).</summary>
internal static class OccupancyValidation
{
    public const int MaxNoteLength = 300;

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
        if (Clean(note)?.Length > MaxNoteLength)
        {
            throw new BusinessException(
                ErrorKind.Validation,
                "NOTE_TOO_LONG",
                "Ghi chú tạm trú tối đa 300 ký tự.",
                "tempResidenceNote");
        }
    }

    /// <summary>Check-in, check-out and transfer record what happened; a planned date belongs to the assignment.</summary>
    public static void EnsureNotInFuture(DateOnly date, DateOnly today, string field, string message)
    {
        if (date > today)
        {
            throw new BusinessException(ErrorKind.Validation, "DATE_IN_FUTURE", message, field);
        }
    }

    /// <summary>Joins the kept note and an addition inside the column's 300 characters; the full text is in the history.</summary>
    public static string JoinNotes(string? kept, string? addition)
    {
        var text = string.Join(" | ", new[] { kept, addition }.Where(n => !string.IsNullOrWhiteSpace(n)));
        return text.Length <= MaxNoteLength ? text : $"{text[..(MaxNoteLength - 1)]}…";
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

    /// <summary>BR-19, BR-20: people move in under a contract held by someone of the room, not by a tenant who left.</summary>
    public static BusinessException ContractHolderLeft(string roomCode, string contractNo) =>
        new(ErrorKind.Conflict, "CONTRACT_HOLDER_LEFT",
            $"Người đứng tên hợp đồng {contractNo} không còn ở phòng {roomCode}. Hãy chuyển hợp đồng sang người đang ở trước khi nhận thêm người.");

    /// <summary>BR-17: an open contract is ended before its holder gives up the room.</summary>
    public static BusinessException HoldsContract() =>
        new(ErrorKind.Conflict, "RESIDENT_HAS_CONTRACT", "Cư dân còn hợp đồng chưa kết thúc. Vui lòng chấm dứt hợp đồng trước.");

    public static BusinessException RepresentativeRequired(string roomCode) =>
        new(ErrorKind.Conflict, "REPRESENTATIVE_REQUIRED",
            $"Phòng {roomCode} đang có người ở nên luôn cần một người đại diện. Hãy đặt người khác làm đại diện thay thế.");

    public static BusinessException RepresentativeMustLiveThere(string roomCode, string field) =>
        new(ErrorKind.Conflict, "REPRESENTATIVE_NOT_LIVING",
            $"Phòng {roomCode} đang có người ở. Người đại diện phải là người đã nhận phòng.", field);

    public static BusinessException RoomCapacityExceeded(int capacity) =>
        new(ErrorKind.Conflict, "ROOM_CAPACITY_EXCEEDED", $"Phòng đã đạt sức chứa tối đa ({capacity} người).", "roomId");

    public static BusinessException ResidentAlreadyActive(string residentName) =>
        new(ErrorKind.Conflict, "RESIDENT_ALREADY_ACTIVE", $"Cư dân '{residentName}' đang có phòng lưu trú hoạt động trên hệ thống.", "residentId");

    public static BusinessException RepresentativeAlreadyExists(string roomCode) =>
        new(ErrorKind.Conflict, "REPRESENTATIVE_ALREADY_EXISTS", $"Phòng {roomCode} đã có người đại diện lưu trú (BR-23).", "isRepresentative");
}
