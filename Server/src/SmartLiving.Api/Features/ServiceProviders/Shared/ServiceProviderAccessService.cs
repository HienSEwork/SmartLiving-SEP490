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

    /// <summary>
    /// The provider pauses its own approved profile (Inactive): the profile and its services are hidden from residents
    /// until the provider resumes it. Idempotent for a profile that is already paused.
    /// </summary>
    public async Task<ServiceProviderResponse> DeactivateAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await serviceProviderRepository.GetByIdAsync(id, cancellationToken)
            ?? throw BusinessException.NotFound("service provider");
        if (entity.Status == ProviderStatus.Inactive) return mapper.Map<ServiceProviderResponse>(entity);
        if (entity.Status != ProviderStatus.Approved)
            throw ServiceProviderRules.Conflict(entity.Status == ProviderStatus.Suspended
                ? "Hồ sơ đang bị quản trị viên đình chỉ."
                : "Chỉ hồ sơ đã được duyệt mới có thể tạm ngưng hoạt động.");
        entity.Pause(clock.GetUtcNow().UtcDateTime);
        await notifications.EnqueueSystemAsync(entity.UserId, "Trạm dịch vụ đã tạm ngưng",
            $"Hồ sơ {entity.BusinessName} đã tạm ngưng. Hồ sơ và dịch vụ tạm ẩn với cư dân cho đến khi bạn mở lại.",
            "ServiceProvider", entity.Id, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return mapper.Map<ServiceProviderResponse>(entity);
    }

    /// <summary>The provider resumes a paused profile; its unchanged, approved content is public again.</summary>
    public async Task<ServiceProviderResponse> ResumeAsync(ServiceProvider entity, CancellationToken cancellationToken)
    {
        if (entity.Status != ProviderStatus.Inactive)
            throw ServiceProviderRules.Conflict(entity.Status == ProviderStatus.Suspended
                ? "Hồ sơ đang bị quản trị viên đình chỉ, bạn không thể tự mở lại."
                : "Chỉ hồ sơ đang tạm ngưng mới có thể mở lại.");
        entity.Resume(clock.GetUtcNow().UtcDateTime);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return mapper.Map<ServiceProviderResponse>(entity);
    }

    /// <summary>An administrator lifts a suspension; the provider must submit the profile for review again.</summary>
    public async Task<ServiceProviderResponse> LiftSuspensionAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await serviceProviderRepository.GetByIdAsync(id, cancellationToken)
            ?? throw BusinessException.NotFound("service provider");
        if (entity.Status != ProviderStatus.Suspended)
            throw ServiceProviderRules.Conflict("Chỉ hồ sơ đang bị đình chỉ mới có thể gỡ đình chỉ.");
        entity.LiftSuspension(clock.GetUtcNow().UtcDateTime);
        await notifications.EnqueueSystemAsync(entity.UserId, "Trạm dịch vụ đã được gỡ đình chỉ",
            $"Hồ sơ {entity.BusinessName} đã được gỡ đình chỉ và chuyển về bản nháp. Hãy kiểm tra lại thông tin rồi gửi duyệt để hiển thị lại với cư dân.",
            "ServiceProvider", entity.Id, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return mapper.Map<ServiceProviderResponse>(entity);
    }

    /// <summary>An administrator suspends a profile with a reason the provider is told; idempotent.</summary>
    public async Task<ServiceProviderResponse> SuspendAsync(Guid id, Guid administratorId, string? reason, CancellationToken cancellationToken)
    {
        var text = reason?.Trim();
        if (string.IsNullOrEmpty(text) || text.Length > 300)
            throw ServiceProviderRules.Invalid("reason", "Vui lòng nhập lý do đình chỉ, tối đa 300 ký tự.");
        var entity = await serviceProviderRepository.GetByIdAsync(id, cancellationToken)
            ?? throw BusinessException.NotFound("service provider");
        if (entity.Status == ProviderStatus.Suspended) return mapper.Map<ServiceProviderResponse>(entity);
        entity.Suspend(text, administratorId, clock.GetUtcNow().UtcDateTime);
        await notifications.EnqueueSystemAsync(entity.UserId, "Trạm dịch vụ bị đình chỉ",
            $"Hồ sơ {entity.BusinessName} đã bị quản trị viên đình chỉ: {text}. Hồ sơ và dịch vụ không còn hiển thị với cư dân.",
            "ServiceProvider", entity.Id, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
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
