namespace SmartLiving.Domain.Exceptions;

/// <summary>Category of a business failure; the API layer maps it to an HTTP status code.</summary>
public enum ErrorKind
{
    Validation,     // 400
    Unauthorized,   // 401
    Forbidden,      // 403
    NotFound,       // 404
    Conflict,       // 409
}

/// <summary>
/// Expected failure of a use case (invalid input, missing record, rule violated). <see cref="Code"/> follows the
/// Report 3 message list where one exists (MSG02, MSG04, …). Anything else is an unexpected 500.
/// </summary>
public class BusinessException(ErrorKind kind, string code, string message, string? field = null) : Exception(message)
{
    public ErrorKind Kind { get; } = kind;
    public string Code { get; } = code;
    public string? Field { get; } = field;

    public static BusinessException NotFound(string what) =>
        new(ErrorKind.NotFound, "NOT_FOUND", $"Không tìm thấy {VietnameseName(what)}.");

    // Callers name the record in English ("room", "Mini-House"); the message shown to users is Vietnamese.
    private static readonly Dictionary<string, string> RecordNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Mini-House"] = "nhà trọ",
        ["MiniHouseDocument"] = "hồ sơ nhà trọ",
        ["room"] = "phòng trọ",
        ["resident"] = "cư dân",
        ["occupancy"] = "thông tin lưu trú",
        ["contract"] = "hợp đồng",
        ["meter reading"] = "chỉ số điện nước",
        ["invoice"] = "hoá đơn",
        ["payment"] = "giao dịch thanh toán",
        ["user"] = "người dùng",
        ["user account"] = "tài khoản",
        ["provider account"] = "tài khoản nhà cung cấp",
        ["avatar"] = "ảnh đại diện",
        ["identity document"] = "giấy tờ tuỳ thân",
        ["notification"] = "thông báo",
        ["maintenance request"] = "yêu cầu bảo trì",
        ["assignment"] = "phân công",
        ["task"] = "công việc",
        ["technician"] = "kỹ thuật viên",
        ["technician profile"] = "hồ sơ kỹ thuật viên",
        ["AI diagnosis"] = "kết quả chẩn đoán AI",
        ["service provider"] = "nhà cung cấp dịch vụ",
        ["service provider profile"] = "hồ sơ nhà cung cấp",
        ["local service"] = "dịch vụ",
        ["service category"] = "danh mục dịch vụ",
    };

    private static string VietnameseName(string what) => RecordNames.TryGetValue(what, out var name) ? name : what;
}
