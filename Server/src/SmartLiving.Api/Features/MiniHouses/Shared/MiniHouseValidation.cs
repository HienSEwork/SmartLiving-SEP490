using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.MiniHouses;

/// <summary>Input validation rules for Mini-House creation and update (FE-03).</summary>
internal static class MiniHouseValidation
{
    public static void Validate(string name, string address, string? ward, string? district, string? city,
        decimal? latitude, decimal? longitude, string? description)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 150)
            throw Invalid("name", "Tên toà nhà bắt buộc và tối đa 150 ký tự.");

        if (string.IsNullOrWhiteSpace(address) || address.Trim().Length > 300)
            throw Invalid("address", "Địa chỉ bắt buộc và tối đa 300 ký tự.");

        if (Clean(ward)?.Length > 100)
            throw Invalid("ward", "Phường/Xã tối đa 100 ký tự.");

        if (Clean(district)?.Length > 100)
            throw Invalid("district", "Quận/Huyện tối đa 100 ký tự.");

        if (Clean(city)?.Length > 100)
            throw Invalid("city", "Tỉnh/Thành phố tối đa 100 ký tự.");

        if (latitude.HasValue && (latitude.Value < -90m || latitude.Value > 90m))
            throw Invalid("latitude", "Vĩ độ (Latitude) phải nằm trong khoảng từ -90 đến 90.");

        if (longitude.HasValue && (longitude.Value < -180m || longitude.Value > 180m))
            throw Invalid("longitude", "Kinh độ (Longitude) phải nằm trong khoảng từ -180 đến 180.");

        if (latitude.HasValue != longitude.HasValue)
            throw Invalid(latitude.HasValue ? "longitude" : "latitude", "Vui lòng nhập đủ cả vĩ độ và kinh độ, hoặc để trống cả hai.");

        if (Clean(description)?.Length > 2000)
            throw Invalid("description", "Mô tả tối đa 2000 ký tự.");
    }

    public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static BusinessException Invalid(string field, string message) =>
        new(ErrorKind.Validation, "MINIHOUSE_VALIDATION", message, field);

    public static BusinessException DuplicateName(string name) =>
        new(ErrorKind.Conflict, "MINIHOUSE_NAME_EXISTS", $"Bạn đã có toà nhà mang tên '{name}'. Vui lòng chọn tên khác.", "name");
}
