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
        // SmartLiving only serves Mini-Houses in Vietnam, so a business pin outside the country is never genuine.
        if (request.Latitude is { } latitude && request.Longitude is { } longitude
            && (latitude is < VietnamMinLatitude or > VietnamMaxLatitude || longitude is < VietnamMinLongitude or > VietnamMaxLongitude))
            throw Invalid("latitude", "Vị trí doanh nghiệp phải nằm trong lãnh thổ Việt Nam.");
    }

    // Bounding box of Vietnam, islands included.
    private const decimal VietnamMinLatitude = 7.0m, VietnamMaxLatitude = 23.5m, VietnamMinLongitude = 102.0m, VietnamMaxLongitude = 117.5m;

    /// <summary>A pin may sit at most this far from where the map service places the typed address.</summary>
    public const double MaxPinDistanceFromAddressMeters = 1000;

    /// <summary>A rejected profile must wait this long before it can be submitted again.</summary>
    public static readonly TimeSpan ResubmitCooldown = TimeSpan.FromMinutes(30);

    /// <summary>Digits only, with the +84 country code written as a leading 0, so "+84 901-234-567" equals "0901234567".</summary>
    public static string NormalizePhone(string phone)
    {
        var digits = new string(phone.Where(char.IsAsciiDigit).ToArray());
        return digits.StartsWith("84", StringComparison.Ordinal) && digits.Length >= 11 ? "0" + digits[2..] : digits;
    }

    /// <summary>Great-circle distance in metres.</summary>
    public static double DistanceMeters(double latitude, double longitude, double otherLatitude, double otherLongitude)
    {
        const double radians = Math.PI / 180;
        var lat1 = latitude * radians; var lat2 = otherLatitude * radians;
        var a = Math.Clamp(Math.Pow(Math.Sin((lat2 - lat1) / 2), 2)
            + Math.Cos(lat1) * Math.Cos(lat2) * Math.Pow(Math.Sin((otherLongitude - longitude) * radians / 2), 2), 0, 1);
        return 6371000 * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }
}
