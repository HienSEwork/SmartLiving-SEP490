using SmartLiving.Api.Features.Notifications;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Repositories;
using ServiceProvider = SmartLiving.Domain.Entities.ServiceProvider;

namespace SmartLiving.Api.Features.LocalServices;

/// <summary>Provider scope, listing validation and administrator notifications shared by the FE-18 use cases.</summary>
public sealed class LocalServiceAccessService(
    ILocalServiceRepository localServiceRepository,
    IServiceProviderRepository providerRepository,
    IServiceCategoryRepository categories,
    IUserRepository users,
    INotificationService notifications)
{
    /// <summary>Business profile (FE-17) of the signed-in provider; it must exist and, unless allowed, be active.</summary>
    public async Task<ServiceProvider> GetOwnProviderAsync(Guid userId, CancellationToken cancellationToken, bool allowSuspended = false)
    {
        var provider = (await providerRepository.FindAsync(p => p.UserId == userId, cancellationToken) is [var mine, ..] ? mine : null)
            ?? throw LocalServiceRules.Conflict("Hãy tạo hồ sơ doanh nghiệp FE-17 trước.");
        if (!allowSuspended && provider.Status is ProviderStatus.Suspended or ProviderStatus.Inactive)
            throw LocalServiceRules.Conflict("Nhà cung cấp đang tạm ngưng hoặc bị đình chỉ, không thể thay đổi dịch vụ.");
        return provider;
    }

    public async Task<LocalService> GetListingAsync(Guid id, CancellationToken cancellationToken) =>
        await localServiceRepository.GetByIdAsync(id, cancellationToken) ?? throw BusinessException.NotFound("local service");

    /// <summary>An active listing of the signed-in provider; NOT_FOUND for other providers' listings.</summary>
    public async Task<LocalService> GetOwnedAsync(Guid userId, Guid id, CancellationToken cancellationToken, bool allowSuspended = false)
    {
        var provider = await GetOwnProviderAsync(userId, cancellationToken, allowSuspended);
        var entity = await GetListingAsync(id, cancellationToken);
        if (entity.ProviderId != provider.Id) throw BusinessException.NotFound("local service");
        if (!entity.IsActive) throw LocalServiceRules.Conflict("Dịch vụ đã ngừng hoạt động.");
        return entity;
    }

    /// <summary>Queues a review request for every active administrator (committed by the caller).</summary>
    public async Task NotifyAdminsAsync(LocalService entity, CancellationToken cancellationToken)
    {
        foreach (var admin in await users.FindAsync(u => u.Role == AppRoles.Admin && u.Status == UserStatus.Active, cancellationToken))
            await notifications.EnqueueSystemAsync(admin.Id, "Dịch vụ chờ xét duyệt", $"Dịch vụ {entity.Name} đang chờ duyệt.", "LocalService", entity.Id, cancellationToken);
    }

    public async Task ValidateAsync(SaveLocalServiceRequest request, Guid providerId, Guid? id, CancellationToken cancellationToken)
    {
        var clean = LocalServiceRules.Clean;
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 150) throw LocalServiceRules.Invalid("name", "Tên dịch vụ bắt buộc, tối đa 150 ký tự.");
        if (clean(request.Description)?.Length > 2000) throw LocalServiceRules.Invalid("description", "Mô tả tối đa 2000 ký tự.");
        if (clean(request.PriceNote)?.Length > 80) throw LocalServiceRules.Invalid("priceNote", "Ghi chú giá tối đa 80 ký tự.");
        if (clean(request.OpeningHours)?.Length > 80) throw LocalServiceRules.Invalid("openingHours", "Giờ hoạt động tối đa 80 ký tự.");
        if (clean(request.Address)?.Length > 300) throw LocalServiceRules.Invalid("address", "Địa chỉ tối đa 300 ký tự.");
        var image = clean(request.ImageUrl);
        if (image is not null && (image.Length > 500 || !Uri.TryCreate(image, UriKind.Absolute, out var uri) || uri.Scheme is not ("https" or "http")))
            throw LocalServiceRules.Invalid("imageUrl", "Đường dẫn ảnh phải là URL http/https, tối đa 500 ký tự.");
        foreach (var price in new[] { request.PriceFrom, request.PriceTo })
            if (price.HasValue && (price < 0 || price > 9999999999999999.99m || decimal.Round(price.Value, 2) != price))
                throw LocalServiceRules.Invalid("priceFrom", "Giá phải không âm, tối đa 2 chữ số thập phân và trong giới hạn lưu trữ.");
        if (request.PriceFrom.HasValue && request.PriceTo.HasValue && request.PriceTo < request.PriceFrom)
            throw LocalServiceRules.Invalid("priceTo", "Giá tối đa phải lớn hơn hoặc bằng giá tối thiểu.");
        if (request.Latitude.HasValue != request.Longitude.HasValue) throw LocalServiceRules.Invalid("latitude", "Nhập cả vĩ độ và kinh độ hoặc để trống cả hai.");
        if (request.Latitude is < -90 or > 90 || request.Latitude.HasValue && decimal.Round(request.Latitude.Value, 6) != request.Latitude)
            throw LocalServiceRules.Invalid("latitude", "Vĩ độ từ -90 đến 90, tối đa 6 chữ số thập phân.");
        if (request.Longitude is < -180 or > 180 || request.Longitude.HasValue && decimal.Round(request.Longitude.Value, 6) != request.Longitude)
            throw LocalServiceRules.Invalid("longitude", "Kinh độ từ -180 đến 180, tối đa 6 chữ số thập phân.");
        var chosen = LocalServiceRules.Categories(request);
        if (chosen.Count == 0) throw LocalServiceRules.Invalid("categoryId", "Chọn ít nhất một danh mục.");
        var active = (await categories.FindAsync(c => c.IsActive, cancellationToken)).Select(c => c.Id).ToHashSet();
        if (chosen.Distinct().Count() != chosen.Count || !chosen.All(active.Contains))
            throw LocalServiceRules.Invalid("categoryId", "Chỉ chọn các danh mục đang hoạt động, không trùng nhau.");
        var name = request.Name.Trim().ToUpperInvariant();
        var others = await localServiceRepository.FindAsync(s => s.ProviderId == providerId && s.Id != id, cancellationToken);
        if (others.Any(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase)))
            throw LocalServiceRules.Conflict("Bạn đã có dịch vụ cùng tên.");
        if (id is null && others.Count(s => s.IsActive) >= LocalServiceRules.MaxActiveListingsPerProvider)
            throw LocalServiceRules.Conflict($"Mỗi nhà cung cấp chỉ được có tối đa {LocalServiceRules.MaxActiveListingsPerProvider} dịch vụ đang hoạt động.");
    }

    /// <summary>Puts a listing in the administrators' review queue. Notifications are committed by the caller.</summary>
    public async Task SendToReviewAsync(LocalService entity, DateTime now, CancellationToken cancellationToken)
    {
        // Residents must be told where to go: the service's own place, or the one an older provider profile still has.
        if (entity.Latitude.HasValue && entity.Address is null)
            throw LocalServiceRules.Invalid("address", "Hãy nhập địa chỉ của dịch vụ trước khi gửi duyệt.");
        if (!entity.Latitude.HasValue && (await providerRepository.GetByIdAsync(entity.ProviderId, cancellationToken))?.Latitude is null)
            throw LocalServiceRules.Invalid("latitude", "Hãy chọn vị trí dịch vụ trên bản đồ trước khi gửi duyệt.");
        if (entity.PublishStatus != PublishStatus.Pending) entity.Submit(now);
        await NotifyAdminsAsync(entity, cancellationToken);
    }

    /// <summary>Listings are only reviewed for providers whose business profile has already been approved.</summary>
    public async Task EnsureProviderApprovedAsync(Guid providerId, CancellationToken cancellationToken)
    {
        var provider = await providerRepository.GetByIdAsync(providerId, cancellationToken)
            ?? throw BusinessException.NotFound("service provider");
        if (provider.Status != ProviderStatus.Approved)
            throw LocalServiceRules.Conflict("Hồ sơ doanh nghiệp phải được duyệt trước khi gửi hoặc duyệt dịch vụ.");
    }
}
