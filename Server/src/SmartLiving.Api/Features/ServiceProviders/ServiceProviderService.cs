using AutoMapper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ServiceProvider = SmartLiving.Domain.Entities.ServiceProvider;
using SmartLiving.Api.Features.Administration;
using SmartLiving.Api.Features.Notifications;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.ServiceProviders;

public sealed class ServiceProviderService(IServiceProviderRepository serviceProviderRepository, IMapper mapper,
    IUnitOfWork unitOfWork, TimeProvider clock, INotificationService notifications,
    IAdministrationService administration) : IServiceProviderService
{
    public async Task<IReadOnlyList<ServiceProviderResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var entities = await serviceProviderRepository.FindAsync(p => p.Status == ProviderStatus.Approved, cancellationToken);
        return mapper.Map<List<ServiceProviderResponse>>(entities);
    }

    public async Task<IReadOnlyList<ServiceProviderResponse>> ListManagementAsync(CancellationToken cancellationToken) =>
        mapper.Map<List<ServiceProviderResponse>>(await serviceProviderRepository.GetAllAsync(cancellationToken));

    public async Task<ServiceProviderResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await serviceProviderRepository.GetByIdAsync(id, cancellationToken)
            ?? throw BusinessException.NotFound("service provider");
        if (entity.Status != ProviderStatus.Approved) throw BusinessException.NotFound("service provider");
        return mapper.Map<ServiceProviderResponse>(entity);
    }

    public async Task<ServiceProviderResponse?> GetMineAsync(Guid userId, CancellationToken cancellationToken)
    {
        var matches = await serviceProviderRepository.FindAsync(p => p.UserId == userId, cancellationToken);
        return matches.Count == 0 ? null : mapper.Map<ServiceProviderResponse>(matches[0]);
    }

    public async Task<ServiceProviderResponse> CreateAsync(Guid userId, SaveProviderProfileRequest request, CancellationToken cancellationToken)
    {
        Validate(request);
        if (await serviceProviderRepository.AnyAsync(p => p.UserId == userId, cancellationToken)) throw Duplicate();
        var now = clock.GetUtcNow().UtcDateTime;
        var entity = new ServiceProvider(Guid.NewGuid(), userId, request.BusinessName.Trim(), request.Phone.Trim(),
            request.Address.Trim(), request.Latitude, request.Longitude, now);
        Apply(entity, request, now);
        await serviceProviderRepository.AddAsync(entity, cancellationToken);
        try { await unitOfWork.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        { throw Duplicate(); }
        return mapper.Map<ServiceProviderResponse>(entity);
    }

    public async Task<ServiceProviderResponse> UpdateMineAsync(Guid userId, SaveProviderProfileRequest request, CancellationToken cancellationToken)
    {
        Validate(request);
        var entity = await Mine(userId, cancellationToken);
        if (entity.Status is ProviderStatus.Pending or ProviderStatus.Suspended)
            throw Conflict("Không thể sửa hồ sơ đang chờ duyệt hoặc đã ngừng hoạt động.");
        if (entity.Status == ProviderStatus.Approved && (!request.Latitude.HasValue || !request.Longitude.HasValue))
            throw Invalid("latitude", "Hồ sơ đã duyệt phải giữ đầy đủ tọa độ.");
        Apply(entity, request, clock.GetUtcNow().UtcDateTime);
        if (entity.Status == ProviderStatus.Pending)
            await NotifyAdmins(entity, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return mapper.Map<ServiceProviderResponse>(entity);
    }

    public async Task<ServiceProviderResponse> SubmitMineAsync(Guid userId, CancellationToken cancellationToken)
    {
        var entity = await Mine(userId, cancellationToken);
        if (entity.Status is not (ProviderStatus.Draft or ProviderStatus.Rejected))
            throw Conflict("Chỉ hồ sơ nháp hoặc bị từ chối mới được gửi duyệt.");
        if (!entity.Latitude.HasValue || !entity.Longitude.HasValue)
            throw Invalid("latitude", "Vui lòng bổ sung vĩ độ và kinh độ trước khi gửi duyệt.");
        Validate(new SaveProviderProfileRequest(entity.BusinessName, entity.Phone, entity.Address,
            entity.Latitude, entity.Longitude, entity.Description, entity.OperatingHours));
        entity.SubmitForReview(clock.GetUtcNow().UtcDateTime);
        await NotifyAdmins(entity, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return mapper.Map<ServiceProviderResponse>(entity);
    }

    public async Task<ServiceProviderResponse> DeactivateMineAsync(Guid userId, CancellationToken cancellationToken) =>
        await DeactivateAsync((await Mine(userId, cancellationToken)).Id, cancellationToken);

    // Called by the admin endpoint, or after resolving the authenticated provider's own profile.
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

    private async Task<ServiceProvider> Mine(Guid userId, CancellationToken cancellationToken)
    {
        var matches = await serviceProviderRepository.FindAsync(p => p.UserId == userId, cancellationToken);
        if (matches.Count == 0) throw BusinessException.NotFound("service provider profile");
        return await serviceProviderRepository.GetByIdAsync(matches[0].Id, cancellationToken)
            ?? throw BusinessException.NotFound("service provider profile");
    }

    public async Task<ServiceProviderResponse> ReviewAsync(Guid id, Guid reviewerId, ReviewProviderRequest request, CancellationToken cancellationToken)
    {
        var entity = await serviceProviderRepository.GetByIdAsync(id, cancellationToken)
            ?? throw BusinessException.NotFound("service provider profile");
        if (entity.Status != ProviderStatus.Pending) throw Conflict("Chỉ hồ sơ đang chờ duyệt mới có thể xét duyệt.");
        if (!request.Approved && (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > 300))
            throw Invalid("reason", "Vui lòng nhập lý do từ chối, tối đa 300 ký tự.");
        if (request.Approved)
        {
            Validate(new SaveProviderProfileRequest(entity.BusinessName, entity.Phone, entity.Address,
                entity.Latitude, entity.Longitude, entity.Description, entity.OperatingHours));
            if (!entity.Latitude.HasValue || !entity.Longitude.HasValue)
                throw Invalid("latitude", "Không thể duyệt hồ sơ chưa có đầy đủ tọa độ.");
        }
        entity.Review(request.Approved, request.Approved ? null : request.Reason!.Trim(), reviewerId, clock.GetUtcNow().UtcDateTime);
        await notifications.EnqueueSystemAsync(entity.UserId,
            request.Approved ? "Hồ sơ doanh nghiệp đã được duyệt" : "Hồ sơ doanh nghiệp bị từ chối",
            request.Approved ? $"Hồ sơ {entity.BusinessName} đã được duyệt." : $"Hồ sơ {entity.BusinessName} bị từ chối: {entity.RejectReason}",
            "ServiceProvider", entity.Id, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return mapper.Map<ServiceProviderResponse>(entity);
    }

    private async Task NotifyAdmins(ServiceProvider entity, CancellationToken cancellationToken)
    {
        var admins = await administration.ListAsync(cancellationToken);
        foreach (var admin in admins.Where(user => user.Role == AppRoles.Admin && user.Status == UserStatus.Active))
            await notifications.EnqueueSystemAsync(admin.Id, "Hồ sơ nhà cung cấp chờ duyệt",
                $"Hồ sơ {entity.BusinessName} đang chờ xét duyệt.", "ServiceProvider", entity.Id, cancellationToken);
    }

    private static void Apply(ServiceProvider entity, SaveProviderProfileRequest request, DateTime now) =>
        entity.UpdateProfile(request.BusinessName.Trim(), request.Phone.Trim(), request.Address.Trim(),
            request.Latitude, request.Longitude, string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            string.IsNullOrWhiteSpace(request.OperatingHours) ? null : request.OperatingHours.Trim(), now);

    private static BusinessException Duplicate() => new(ErrorKind.Conflict, "PROVIDER_EXISTS", "Tài khoản đã có hồ sơ nhà cung cấp.");
    private static BusinessException Conflict(string message) => new(ErrorKind.Conflict, "PROVIDER_STATUS", message);
    private static BusinessException Invalid(string field, string message) => new(ErrorKind.Validation, "PROVIDER_VALIDATION", message, field);

    private static void Validate(SaveProviderProfileRequest request)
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
