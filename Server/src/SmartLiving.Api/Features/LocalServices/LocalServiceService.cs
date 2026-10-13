using AutoMapper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SmartLiving.Api.Features.Administration;
using SmartLiving.Api.Features.Notifications;
using SmartLiving.Api.Features.ServiceProviders;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.LocalServices;

public sealed class LocalServiceService(ILocalServiceRepository localServiceRepository, IMapper mapper,
    IServiceProviderService providers, IServiceCategoryRepository categories, IUnitOfWork unitOfWork,
    TimeProvider clock, INotificationService notifications, IAdministrationService administration) : ILocalServiceService
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;
    private static BusinessException Conflict(string message) => new(ErrorKind.Conflict, "LOCAL_SERVICE_STATUS", message);
    private static BusinessException Invalid(string field, string message) => new(ErrorKind.Validation, "LOCAL_SERVICE_VALIDATION", message, field);
    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    public async Task<IReadOnlyList<LocalServiceResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var entities = await localServiceRepository.FindAsync(s => s.IsActive && s.PublishStatus == PublishStatus.Published, cancellationToken);
        var approvedIds = (await providers.ListAsync(cancellationToken)).Select(p => p.Id).ToHashSet();
        var categoryIds = (await categories.FindAsync(c => c.IsActive, cancellationToken)).Select(c => c.Id).ToHashSet();
        return mapper.Map<List<LocalServiceResponse>>(entities.Where(s => approvedIds.Contains(s.ProviderId) && categoryIds.Contains(s.CategoryId)));
    }

    public async Task<LocalServiceResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await Listing(id, cancellationToken);
        if (!entity.IsActive || entity.PublishStatus != PublishStatus.Published
            || !await categories.AnyAsync(c => c.Id == entity.CategoryId && c.IsActive, cancellationToken))
            throw BusinessException.NotFound("local service");
        var provider = await providers.GetByIdAsync(entity.ProviderId, cancellationToken);
        var response = mapper.Map<LocalServiceResponse>(entity);
        return response with { Latitude = response.Latitude ?? provider.Latitude, Longitude = response.Longitude ?? provider.Longitude };
    }

    public async Task<IReadOnlyList<LocalServiceResponse>> ListMineAsync(Guid userId, CancellationToken cancellationToken)
    {
        var provider = await providers.GetMineAsync(userId, cancellationToken);
        return provider is null ? [] : mapper.Map<List<LocalServiceResponse>>(
            (await localServiceRepository.FindAsync(s => s.ProviderId == provider.Id, cancellationToken)).OrderByDescending(s => s.UpdatedAt));
    }

    public async Task<IReadOnlyList<LocalServiceResponse>> ListManagementAsync(CancellationToken cancellationToken) =>
        mapper.Map<List<LocalServiceResponse>>((await localServiceRepository.GetAllAsync(cancellationToken)).OrderByDescending(s => s.UpdatedAt));

    public async Task<LocalServiceResponse> CreateAsync(Guid userId, SaveLocalServiceRequest request, CancellationToken cancellationToken)
    {
        var provider = await OwnProvider(userId, cancellationToken);
        await Validate(request, provider.Id, null, cancellationToken);
        var entity = new LocalService(Guid.NewGuid(), provider.Id, request.CategoryId, request.Name.Trim(),
            Clean(request.Description), request.PriceFrom, request.PriceTo, Clean(request.OpeningHours), Now);
        Apply(entity, request);
        await localServiceRepository.AddAsync(entity, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return mapper.Map<LocalServiceResponse>(entity);
    }

    public async Task<LocalServiceResponse> UpdateAsync(Guid userId, Guid id, SaveLocalServiceRequest request, CancellationToken cancellationToken)
    {
        var entity = await Owned(userId, id, cancellationToken);
        if (entity.PublishStatus == PublishStatus.Pending) throw Conflict("Dịch vụ đang chờ duyệt, không thể chỉnh sửa.");
        await Validate(request, entity.ProviderId, id, cancellationToken);
        Apply(entity, request);
        if (entity.PublishStatus == PublishStatus.Pending) await NotifyAdmins(entity, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return mapper.Map<LocalServiceResponse>(entity);
    }

    public async Task<LocalServiceResponse> SubmitAsync(Guid userId, Guid id, CancellationToken cancellationToken)
    {
        var entity = await Owned(userId, id, cancellationToken);
        if (entity.PublishStatus is not (PublishStatus.Draft or PublishStatus.Rejected))
            throw Conflict("Chỉ bản nháp hoặc dịch vụ bị từ chối mới được gửi duyệt.");
        await Validate(Current(entity), entity.ProviderId, entity.Id, cancellationToken);
        entity.Submit(Now);
        await NotifyAdmins(entity, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return mapper.Map<LocalServiceResponse>(entity);
    }

    public async Task<LocalServiceResponse> PublishAsync(Guid userId, Guid id, bool published, CancellationToken cancellationToken)
    {
        // Unpublishing remains available even while the provider profile awaits re-review.
        var entity = await Owned(userId, id, cancellationToken, allowSuspended: !published);
        if (entity.PublishStatus is not (PublishStatus.Published or PublishStatus.Unpublished))
            throw Conflict("Dịch vụ chưa được duyệt, không thể công khai hoặc ẩn theo cách này.");
        if (published)
        {
            var provider = await OwnProvider(userId, cancellationToken);
            if (provider.Status != ProviderStatus.Approved) throw Conflict("Hồ sơ nhà cung cấp phải được duyệt trước khi công khai.");
            await Validate(Current(entity), entity.ProviderId, entity.Id, cancellationToken);
        }
        if ((entity.PublishStatus == PublishStatus.Published) != published)
        {
            entity.SetPublished(published, Now);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        return mapper.Map<LocalServiceResponse>(entity);
    }

    public async Task<LocalServiceResponse> ReviewAsync(Guid id, Guid reviewerId, ReviewLocalServiceRequest request, CancellationToken cancellationToken)
    {
        var entity = await Listing(id, cancellationToken);
        if (!entity.IsActive || entity.PublishStatus != PublishStatus.Pending) throw Conflict("Chỉ dịch vụ chờ duyệt mới có thể xét duyệt.");
        var reason = Clean(request.Reason);
        if (!request.Approved && (reason is null || reason.Length > 300)) throw Invalid("reason", "Nhập lý do từ chối, tối đa 300 ký tự.");
        if (request.Approved) await Validate(Current(entity), entity.ProviderId, entity.Id, cancellationToken);
        // Resolve the profile owner through its feature service, never a cross-feature repository.
        var provider = (await providers.ListManagementAsync(cancellationToken)).FirstOrDefault(p => p.Id == entity.ProviderId)
            ?? throw BusinessException.NotFound("service provider");
        if (provider.Status == ProviderStatus.Suspended) throw Conflict("Hồ sơ nhà cung cấp đã ngừng hoạt động.");
        // ServiceProviderResponse intentionally omits UserId; resolve recipient via administration's user list and own profile service.
        Guid? ownerId = null;
        foreach (var user in (await administration.ListAsync(cancellationToken)).Where(u => u.Role == AppRoles.Provider))
            if ((await providers.GetMineAsync(user.Id, cancellationToken))?.Id == provider.Id) { ownerId = user.Id; break; }
        if (ownerId is null) throw BusinessException.NotFound("provider account");
        entity.Review(request.Approved, request.Approved ? null : reason, reviewerId, Now);
        await notifications.EnqueueSystemAsync(ownerId.Value,
            request.Approved ? "Dịch vụ đã được duyệt" : "Dịch vụ bị từ chối",
            request.Approved ? $"Dịch vụ {entity.Name} đã được duyệt. Bạn có thể công khai khi hồ sơ doanh nghiệp được duyệt."
                : $"Dịch vụ {entity.Name} bị từ chối: {reason}", "LocalService", entity.Id, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return mapper.Map<LocalServiceResponse>(entity);
    }

    public async Task<IReadOnlyList<ServiceCategoryResponse>> CategoriesAsync(bool includeInactive, CancellationToken cancellationToken) =>
        (await categories.GetAllAsync(cancellationToken)).Where(c => includeInactive || c.IsActive).OrderBy(c => c.SortOrder).ThenBy(c => c.Name)
            .Select(MapCategory).ToList();

    public async Task<ServiceCategoryResponse> SaveCategoryAsync(Guid? id, SaveServiceCategoryRequest request, CancellationToken cancellationToken)
    {
        var code = request.Code?.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code) || code.Length > 40 || code.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_' && c != '-'))
            throw Invalid("code", "Mã danh mục tối đa 40 ký tự, chỉ gồm chữ, số, dấu - hoặc _.");
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 80) throw Invalid("name", "Tên danh mục bắt buộc, tối đa 80 ký tự.");
        if (Clean(request.Icon)?.Length > 80) throw Invalid("icon", "Biểu tượng tối đa 80 ký tự.");
        if (request.SortOrder < 0) throw Invalid("sortOrder", "Thứ tự phải từ 0 trở lên.");
        if ((await categories.GetAllAsync(cancellationToken)).Any(c => c.Id != id && string.Equals(c.Code, code, StringComparison.OrdinalIgnoreCase))) throw Conflict("Mã danh mục đã tồn tại.");
        var entity = id.HasValue ? await categories.GetByIdAsync(id.Value, cancellationToken) ?? throw BusinessException.NotFound("service category")
            : new ServiceCategory(Guid.NewGuid(), code, request.Name.Trim(), Clean(request.Icon), request.SortOrder);
        entity.Update(code, request.Name.Trim(), Clean(request.Icon), request.SortOrder, request.IsActive);
        if (!id.HasValue) await categories.AddAsync(entity, cancellationToken);
        try { await unitOfWork.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        { throw Conflict("Mã danh mục đã tồn tại."); }
        return MapCategory(entity);
    }

    public async Task DeleteCategoryAsync(Guid id, CancellationToken cancellationToken)
    {
        var category = await categories.GetByIdAsync(id, cancellationToken) ?? throw BusinessException.NotFound("service category");
        if (await localServiceRepository.AnyAsync(s => s.CategoryId == id, cancellationToken))
            throw Conflict("Danh mục đang được sử dụng; hãy ngừng sử dụng thay vì xóa để giữ lịch sử.");
        categories.Remove(category);
        try { await unitOfWork.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException) { throw Conflict("Danh mục đang được sử dụng, không thể xóa."); }
    }

    private async Task<ServiceProviderResponse> OwnProvider(Guid userId, CancellationToken cancellationToken, bool allowSuspended = false)
    {
        var provider = await providers.GetMineAsync(userId, cancellationToken) ?? throw Conflict("Hãy tạo hồ sơ doanh nghiệp FE-17 trước.");
        if (!allowSuspended && provider.Status == ProviderStatus.Suspended) throw Conflict("Hồ sơ đã ngừng hoạt động.");
        return provider;
    }
    private async Task<LocalService> Listing(Guid id, CancellationToken cancellationToken) =>
        await localServiceRepository.GetByIdAsync(id, cancellationToken) ?? throw BusinessException.NotFound("local service");
    private async Task<LocalService> Owned(Guid userId, Guid id, CancellationToken cancellationToken, bool allowSuspended = false)
    {
        var provider = await OwnProvider(userId, cancellationToken, allowSuspended);
        var entity = await Listing(id, cancellationToken);
        if (entity.ProviderId != provider.Id) throw BusinessException.NotFound("local service");
        if (!entity.IsActive) throw Conflict("Dịch vụ đã ngừng hoạt động.");
        return entity;
    }
    private void Apply(LocalService entity, SaveLocalServiceRequest request) =>
        entity.UpdateDetails(request.CategoryId, request.Name.Trim(), Clean(request.Description), request.PriceFrom,
            request.PriceTo, Clean(request.PriceNote), Clean(request.OpeningHours), Clean(request.ImageUrl), request.Latitude, request.Longitude, Now);
    private static SaveLocalServiceRequest Current(LocalService s) => new(s.CategoryId, s.Name, s.Description,
        s.PriceFrom, s.PriceTo, s.PriceNote, s.OpeningHours, s.ImageUrl, s.Latitude, s.Longitude);
    private static ServiceCategoryResponse MapCategory(ServiceCategory c) => new(c.Id, c.Code, c.Name, c.Icon, c.SortOrder, c.IsActive);
    private async Task NotifyAdmins(LocalService entity, CancellationToken cancellationToken)
    {
        foreach (var admin in (await administration.ListAsync(cancellationToken)).Where(u => u.Role == AppRoles.Admin && u.Status == UserStatus.Active))
            await notifications.EnqueueSystemAsync(admin.Id, "Dịch vụ chờ xét duyệt", $"Dịch vụ {entity.Name} đang chờ duyệt.", "LocalService", entity.Id, cancellationToken);
    }
    private async Task Validate(SaveLocalServiceRequest request, Guid providerId, Guid? id, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 150) throw Invalid("name", "Tên dịch vụ bắt buộc, tối đa 150 ký tự.");
        if (Clean(request.Description)?.Length > 2000) throw Invalid("description", "Mô tả tối đa 2000 ký tự.");
        if (Clean(request.PriceNote)?.Length > 80) throw Invalid("priceNote", "Ghi chú giá tối đa 80 ký tự.");
        if (Clean(request.OpeningHours)?.Length > 80) throw Invalid("openingHours", "Giờ hoạt động tối đa 80 ký tự.");
        var image = Clean(request.ImageUrl);
        if (image is not null && (image.Length > 500 || !Uri.TryCreate(image, UriKind.Absolute, out var uri) || uri.Scheme is not ("https" or "http")))
            throw Invalid("imageUrl", "Đường dẫn ảnh phải là URL http/https, tối đa 500 ký tự.");
        foreach (var price in new[] { request.PriceFrom, request.PriceTo })
            if (price.HasValue && (price < 0 || price > 9999999999999999.99m || decimal.Round(price.Value, 2) != price))
                throw Invalid("priceFrom", "Giá phải không âm, tối đa 2 chữ số thập phân và trong giới hạn lưu trữ.");
        if (request.PriceFrom.HasValue && request.PriceTo.HasValue && request.PriceTo < request.PriceFrom)
            throw Invalid("priceTo", "Giá tối đa phải lớn hơn hoặc bằng giá tối thiểu.");
        if (request.Latitude.HasValue != request.Longitude.HasValue) throw Invalid("latitude", "Nhập cả vĩ độ và kinh độ hoặc để trống cả hai.");
        if (request.Latitude is < -90 or > 90 || request.Latitude.HasValue && decimal.Round(request.Latitude.Value, 6) != request.Latitude)
            throw Invalid("latitude", "Vĩ độ từ -90 đến 90, tối đa 6 chữ số thập phân.");
        if (request.Longitude is < -180 or > 180 || request.Longitude.HasValue && decimal.Round(request.Longitude.Value, 6) != request.Longitude)
            throw Invalid("longitude", "Kinh độ từ -180 đến 180, tối đa 6 chữ số thập phân.");
        if (!await categories.AnyAsync(c => c.Id == request.CategoryId && c.IsActive, cancellationToken)) throw Invalid("categoryId", "Chọn một danh mục đang hoạt động.");
        var name = request.Name.Trim().ToUpperInvariant();
        if ((await localServiceRepository.FindAsync(s => s.ProviderId == providerId && s.Id != id, cancellationToken)).Any(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase)))
            throw Conflict("Bạn đã có dịch vụ cùng tên.");
    }
}
