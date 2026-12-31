using AutoMapper;
using System.Globalization;
using System.Text;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Discovery;

public sealed class SearchNearbyHandler(ILocalServiceRepository services, IServiceProviderRepository providers,
    IServiceCategoryRepository categories, IMapper mapper)
{
    public async Task<IReadOnlyList<DiscoveryServiceResponse>> HandleAsync(NearbySearchRequest request, CancellationToken cancellationToken)
    {
        if (!request.Latitude.HasValue || !double.IsFinite(request.Latitude.Value) || request.Latitude is < -90 or > 90)
            throw Invalid("latitude", "Nhập vĩ độ hợp lệ từ -90 đến 90.");
        if (!request.Longitude.HasValue || !double.IsFinite(request.Longitude.Value) || request.Longitude is < -180 or > 180)
            throw Invalid("longitude", "Nhập kinh độ hợp lệ từ -180 đến 180.");
        if (request.RadiusMeters is not (500 or 1000 or 2000 or 5000))
            throw Invalid("radiusMeters", "Bán kính hỗ trợ: 500 m, 1 km, 2 km hoặc 5 km.");
        if (request.Keyword?.Trim().Length > 100) throw Invalid("keyword", "Từ khóa tối đa 100 ký tự.");
        if (request.CategoryId == Guid.Empty) throw Invalid("categoryId", "Danh mục không hợp lệ.");
        var approved = (await providers.FindAsync(p => p.Status == ProviderStatus.Approved, cancellationToken)).ToDictionary(p => p.Id);
        var activeCategories = (await categories.FindAsync(c => c.IsActive, cancellationToken)).ToDictionary(c => c.Id);
        var listings = await services.FindAsync(s => s.IsActive && s.PublishStatus == PublishStatus.Published
            && (!request.CategoryId.HasValue || s.CategoryId == request.CategoryId.Value
                || s.OtherCategories.Any(c => c.CategoryId == request.CategoryId.Value)), cancellationToken);
        var keyword = SearchText(request.Keyword ?? string.Empty);
        var results = new List<DiscoveryServiceResponse>();
        foreach (var listing in listings)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!approved.TryGetValue(listing.ProviderId, out var provider)) continue;
            var shown = listing.CategoryIds.Where(activeCategories.ContainsKey).Select(id => activeCategories[id]).ToList();
            // A category that is no longer used cannot be searched, even if the listing has another one.
            if (shown.Count == 0 || (request.CategoryId is { } wanted && !activeCategories.ContainsKey(wanted))) continue;
            var location = DiscoveryProfile.Location(listing, provider);
            if (location is null) continue;
            var distance = Distance(request.Latitude.Value, request.Longitude.Value, location.Value.Latitude, location.Value.Longitude);
            if (distance > request.RadiusMeters) continue;
            if (keyword.Length != 0 && !SearchText($"{listing.Name} {listing.Description} {provider.BusinessName} {DiscoveryProfile.Address(listing.Address, provider)}")
                .Contains(keyword, StringComparison.Ordinal)) continue;
            results.Add(DiscoveryProfile.Complete(mapper.Map<DiscoveryServiceResponse>(listing), provider, shown,
                location.Value.Latitude, location.Value.Longitude) with { DistanceMeters = Math.Round(distance, 1) });
        }
        return results.OrderBy(s => s.DistanceMeters).ThenBy(s => s.Name, StringComparer.Ordinal).ThenBy(s => s.Id).ToList();
    }

    private static BusinessException Invalid(string field, string message) => new(ErrorKind.Validation, "MSG03", message, field);

    // Great-circle distance in metres; longitude wrap and floating-point rounding are handled by atan2/clamp.
    private static double Distance(double latitude, double longitude, double otherLatitude, double otherLongitude)
    {
        const double radians = Math.PI / 180;
        var dLat = (otherLatitude - latitude) * radians;
        var dLon = (otherLongitude - longitude) * radians;
        var a = Math.Pow(Math.Sin(dLat / 2), 2) + Math.Cos(latitude * radians) * Math.Cos(otherLatitude * radians) * Math.Pow(Math.Sin(dLon / 2), 2);
        a = Math.Clamp(a, 0, 1);
        return 6371000 * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }

    private static string SearchText(string text)
    {
        var normalized = text.Trim().Normalize(NormalizationForm.FormD);
        var result = new StringBuilder(normalized.Length);
        foreach (var character in normalized)
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
                result.Append(character is 'đ' or 'Đ' ? 'd' : char.ToLowerInvariant(character));
        return result.ToString().Normalize(NormalizationForm.FormC);
    }
}
