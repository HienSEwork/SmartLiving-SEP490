using SmartLiving.Domain.Exceptions;
using ServiceProvider = SmartLiving.Domain.Entities.ServiceProvider;

namespace SmartLiving.Api.Features.ServiceProviders;

/// <summary>Profile validation and errors shared by the FE-17 use cases.</summary>
internal static class ServiceProviderRules
{
    public static BusinessException Duplicate() => new(ErrorKind.Conflict, "PROVIDER_EXISTS", "Tài khoản đã có hồ sơ nhà cung cấp.");
    public static BusinessException Conflict(string message) => new(ErrorKind.Conflict, "PROVIDER_STATUS", message);
    public static BusinessException Invalid(string field, string message) => new(ErrorKind.Validation, "PROVIDER_VALIDATION", message, field);

    /// <summary>The stored profile as a request, to re-validate it before submit or approval.</summary>
    public static SaveProviderProfileRequest Current(ServiceProvider entity) => new(entity.BusinessName, entity.Phone, entity.Address,
        entity.Latitude, entity.Longitude, entity.Description, entity.OperatingHours);

    public static void Apply(ServiceProvider entity, SaveProviderProfileRequest request, DateTime now) =>
        entity.UpdateProfile(request.BusinessName.Trim(), request.Phone.Trim(), request.Address.Trim(),
            request.Latitude, request.Longitude, string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            string.IsNullOrWhiteSpace(request.OperatingHours) ? null : request.OperatingHours.Trim(), now);

    public static void Validate(SaveProviderProfileRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.BusinessName) || request.BusinessName.Trim().Length > 150)
            throw Invalid("businessName", "Tên doanh nghiệp bắt buộc, tối đa 150 ký tự.");
        if (string.IsNullOrWhiteSpace(request.Address) || request.Address.Trim().Length > 300)
            throw Invalid("address", "Địa chỉ bắt buộc, tối đa 300 ký tự.");
        if (string.IsNullOrWhiteSpace(request.Phone) || request.Phone.Trim().Length is < 8 or > 20
            || request.Phone.Trim().Any(c => !char.IsAsciiDigit(c) && c != '+' && c != ' ' && c != '-' && c != '(' && c != ')')
            || request.Phone.Count(char.IsAsciiDigit) < 8)
            throw Invalid("phone", "Số điện thoại phải có ít nhất 8 chữ số, tối đa 20 ký tự.");
        if (request.Description?.Trim().Length > 2000) throw Invalid("description", "Mô tả tối đa 2000 ký tự.");
        if (request.OperatingHours?.Trim().Length > 100) throw Invalid("operatingHours", "Giờ hoạt động tối đa 100 ký tự.");
        if (request.Latitude.HasValue != request.Longitude.HasValue)
            throw Invalid("latitude", "Vĩ độ và kinh độ phải được nhập cùng nhau.");
        if (request.Latitude is < -90 or > 90 || (request.Latitude.HasValue && decimal.Round(request.Latitude.Value, 6) != request.Latitude))
            throw Invalid("latitude", "Vĩ độ từ -90 đến 90, tối đa 6 chữ số thập phân.");
        if (request.Longitude is < -180 or > 180 || (request.Longitude.HasValue && decimal.Round(request.Longitude.Value, 6) != request.Longitude))
            throw Invalid("longitude", "Kinh độ từ -180 đến 180, tối đa 6 chữ số thập phân.");
    }
}
