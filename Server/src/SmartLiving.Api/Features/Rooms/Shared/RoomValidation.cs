using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.Rooms;

/// <summary>Input rules shared by Create Room and Update Room (FE-04).</summary>
internal static class RoomValidation
{
    public static void Validate(string code, int? floor, decimal? area, decimal price, int capacity,
        string? electricMeterCode, string? waterMeterCode, string? description)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Trim().Length > 30)
            throw Invalid("roomCode", "Mã phòng bắt buộc và tối đa 30 ký tự.");
        if (floor is < 0)
            throw Invalid("floor", "Tầng phải từ 0 trở lên (0 là tầng trệt).");
        if (area is <= 0 or > 999999.99m || (area.HasValue && decimal.Round(area.Value, 2) != area.Value))
            throw Invalid("area", "Diện tích phải lớn hơn 0, tối đa 999999,99 m² và có tối đa 2 chữ số thập phân.");
        if (price is <= 0 or > 9999999999999999.99m || decimal.Round(price, 2) != price)
            throw Invalid("monthlyPrice", "Giá thuê phải lớn hơn 0, trong giới hạn lưu trữ và có tối đa 2 chữ số thập phân.");
        if (capacity is < 1 or > 20)
            throw Invalid("capacity", "Sức chứa phải từ 1 đến 20 người.");
        if (Clean(electricMeterCode)?.Length > 50)
            throw Invalid("electricMeterCode", "Mã công tơ điện tối đa 50 ký tự.");
        if (Clean(waterMeterCode)?.Length > 50)
            throw Invalid("waterMeterCode", "Mã công tơ nước tối đa 50 ký tự.");
        if (Clean(description)?.Length > 1000)
            throw Invalid("description", "Mô tả tối đa 1000 ký tự.");
    }

    public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static BusinessException Invalid(string field, string message) => new(ErrorKind.Validation, "ROOM_VALIDATION", message, field);

    /// <summary>BR-15.</summary>
    public static BusinessException DuplicateMeter(string field, string code) =>
        new(ErrorKind.Conflict, "METER_CODE_IN_USE", $"Mã công tơ {code} đang được gắn cho một phòng khác.", field);

    public static BusinessException DuplicateCode() =>
        new(ErrorKind.Conflict, "ROOM_CODE_EXISTS", "Mã phòng đã tồn tại trong nhà này (kể cả phòng đã ngừng sử dụng).", "roomCode");
}
