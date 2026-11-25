using AutoMapper;
using SmartLiving.Api.Features.Notifications;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Maps;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;
using ServiceProvider = SmartLiving.Domain.Entities.ServiceProvider;

namespace SmartLiving.Api.Features.ServiceProviders;

/// <summary>Provider's own profile, deactivation and administrator notifications shared by the FE-17 use cases.</summary>
public sealed class ServiceProviderAccessService(
    IServiceProviderRepository serviceProviderRepository,
    IUserRepository users,
    INotificationService notifications,
    IUnitOfWork unitOfWork,
    IMapper mapper,
    IAddressSearchClient addresses,
    TimeProvider clock)
{
    /// <summary>The signed-in provider's profile (tracked); NOT_FOUND when they have none.</summary>
    public async Task<ServiceProvider> GetMineAsync(Guid userId, CancellationToken cancellationToken)
    {
        var matches = await serviceProviderRepository.FindAsync(p => p.UserId == userId, cancellationToken);
        if (matches.Count == 0) throw BusinessException.NotFound("service provider profile");
        return await serviceProviderRepository.GetByIdAsync(matches[0].Id, cancellationToken)
            ?? throw BusinessException.NotFound("service provider profile");
    }

    /// <summary>Hides the profile and its services from residents; idempotent.</summary>
    public async Task<ServiceProviderResponse> DeactivateAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await serviceProviderRepository.GetByIdAsync(id, cancellationToken)
            ?? throw BusinessException.NotFound("service provider");
        if (entity.Status != ProviderStatus.Suspended)
        {
            entity.Deactivate(clock.GetUtcNow().UtcDateTime);
            await notifications.EnqueueSystemAsync(entity.UserId, "Hồ sơ doanh nghiệp ngừng hoạt động",
                $"Hồ sơ {entity.BusinessName} đã ngừng hoạt động. Hồ sơ và dịch vụ không còn hiển thị công khai.",
                "ServiceProvider", entity.Id, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        return mapper.Map<ServiceProviderResponse>(entity);
    }

    /// <summary>
    /// Anti-spam checks run whenever a profile enters review: the phone must not belong to another live profile and
    /// the map pin must match the typed address.
    /// </summary>
    public async Task CheckBeforeReviewAsync(ServiceProvider entity, CancellationToken cancellationToken)
    {
        await EnsurePhoneNotTakenAsync(entity, cancellationToken);
        await VerifyAddressMatchesPinAsync(entity, cancellationToken);
    }

    /// <summary>One phone number may back only one pending or approved business profile.</summary>
    public async Task EnsurePhoneNotTakenAsync(ServiceProvider entity, CancellationToken cancellationToken)
    {
        var phone = ServiceProviderRules.NormalizePhone(entity.Phone);
        var live = await serviceProviderRepository.FindAsync(p => p.Id != entity.Id
            && (p.Status == ProviderStatus.Pending || p.Status == ProviderStatus.Approved), cancellationToken);
        if (live.Any(p => ServiceProviderRules.NormalizePhone(p.Phone) == phone))
            throw ServiceProviderRules.Conflict("Số điện thoại này đã được dùng cho một hồ sơ doanh nghiệp khác đang hoạt động hoặc chờ duyệt.");
    }

    /// <summary>
    /// Looks the typed address up again and rejects a pin that lies far from every match. When the map service is
    /// unavailable the check is skipped so an outage never blocks submission (CR12); the administrator still reviews it.
    /// </summary>
    public async Task VerifyAddressMatchesPinAsync(ServiceProvider entity, CancellationToken cancellationToken)
    {
        if (entity.Latitude is not { } latitude || entity.Longitude is not { } longitude) return;
        var query = string.Join(' ', entity.Address.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (query.Length > 180) query = query[..180];
        if (query.Length < 3) return;
        MapAddressSearchResult result;
        try { result = await addresses.SearchAsync(query, cancellationToken); }
        catch (Exception exception) when ((exception is HttpRequestException or TaskCanceledException) && !cancellationToken.IsCancellationRequested)
        { return; }
        if (!result.Available) return;
        if (result.Addresses.Count == 0)
            throw ServiceProviderRules.Invalid("address", "Không tìm thấy địa chỉ này trên bản đồ. Hãy chọn địa chỉ từ danh sách gợi ý rồi bổ sung số nhà.");
        var nearest = result.Addresses.Min(a => ServiceProviderRules.DistanceMeters((double)latitude, (double)longitude, a.Latitude, a.Longitude));
        if (nearest > ServiceProviderRules.MaxPinDistanceFromAddressMeters)
            throw ServiceProviderRules.Invalid("latitude",
                $"Vị trí ghim cách địa chỉ đã nhập khoảng {nearest / 1000:0.#} km. Hãy đặt ghim đúng tại địa chỉ doanh nghiệp (sai lệch tối đa {ServiceProviderRules.MaxPinDistanceFromAddressMeters:0} m).");
    }

    /// <summary>Queues a review request for every active administrator (committed by the caller).</summary>
    public async Task NotifyAdminsAsync(ServiceProvider entity, CancellationToken cancellationToken)
    {
        var admins = await users.FindAsync(user => user.Role == AppRoles.Admin && user.Status == UserStatus.Active, cancellationToken);
        foreach (var admin in admins)
            await notifications.EnqueueSystemAsync(admin.Id, "Hồ sơ nhà cung cấp chờ duyệt",
                $"Hồ sơ {entity.BusinessName} đang chờ xét duyệt.", "ServiceProvider", entity.Id, cancellationToken);
    }
}
