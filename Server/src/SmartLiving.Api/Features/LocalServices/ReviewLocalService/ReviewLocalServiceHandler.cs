using AutoMapper;
using SmartLiving.Api.Features.Notifications;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.LocalServices;

public sealed class ReviewLocalServiceHandler(
    LocalServiceAccessService access,
    IServiceProviderRepository providerRepository,
    IUserRepository users,
    INotificationService notifications,
    IUnitOfWork unitOfWork,
    IMapper mapper,
    TimeProvider clock)
{
    public async Task<LocalServiceResponse> HandleAsync(Guid id, Guid reviewerId, ReviewLocalServiceRequest request, CancellationToken cancellationToken)
    {
        var entity = await access.GetListingAsync(id, cancellationToken);
        // An administrator may also decide a listing still waiting for its sponsoring owner, so a provider is never stuck
        // when that owner does not respond.
        if (!entity.IsActive || entity.PublishStatus is not (PublishStatus.Pending or PublishStatus.AwaitingSponsor))
            throw LocalServiceRules.Conflict("Chỉ dịch vụ chờ duyệt mới có thể xét duyệt.");
        var reason = LocalServiceRules.Clean(request.Reason);
        if (!request.Approved && (reason is null || reason.Length > 300)) throw LocalServiceRules.Invalid("reason", "Nhập lý do từ chối, tối đa 300 ký tự.");
        if (request.Approved) await access.ValidateAsync(LocalServiceRules.Current(entity), entity.ProviderId, entity.Id, cancellationToken);
        var provider = await providerRepository.GetByIdAsync(entity.ProviderId, cancellationToken)
            ?? throw BusinessException.NotFound("service provider");
        if (provider.Status == ProviderStatus.Suspended) throw LocalServiceRules.Conflict("Hồ sơ nhà cung cấp đã ngừng hoạt động.");
        if (request.Approved && provider.Status != ProviderStatus.Approved)
            throw LocalServiceRules.Conflict("Hồ sơ doanh nghiệp phải được duyệt trước khi duyệt dịch vụ.");
        // The decision goes to the provider's account, which must still hold the Provider role.
        var owner = await users.GetByIdAsync(provider.UserId, cancellationToken);
        if (owner is null || owner.Role != UserRoles.Provider) throw BusinessException.NotFound("provider account");
        entity.Review(request.Approved, request.Approved ? null : reason, reviewerId, clock.GetUtcNow().UtcDateTime);
        await notifications.EnqueueSystemAsync(owner.Id,
            request.Approved ? "Dịch vụ đã được duyệt" : "Dịch vụ bị từ chối",
            request.Approved ? $"Dịch vụ {entity.Name} đã được duyệt. Bạn có thể công khai khi hồ sơ doanh nghiệp được duyệt."
                : $"Dịch vụ {entity.Name} bị từ chối: {reason}", "LocalService", entity.Id, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return mapper.Map<LocalServiceResponse>(entity);
    }
}
