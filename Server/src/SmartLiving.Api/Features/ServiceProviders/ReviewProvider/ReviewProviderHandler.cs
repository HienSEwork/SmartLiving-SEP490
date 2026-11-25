using AutoMapper;
using SmartLiving.Api.Features.Notifications;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.ServiceProviders;

public sealed class ReviewProviderHandler(
    IServiceProviderRepository serviceProviderRepository,
    ServiceProviderAccessService access,
    INotificationService notifications,
    IUnitOfWork unitOfWork,
    IMapper mapper,
    TimeProvider clock)
{
    public async Task<ServiceProviderResponse> HandleAsync(Guid id, Guid reviewerId, ReviewProviderRequest request, CancellationToken cancellationToken)
    {
        var entity = await serviceProviderRepository.GetByIdAsync(id, cancellationToken)
            ?? throw BusinessException.NotFound("service provider profile");
        if (entity.Status != ProviderStatus.Pending) throw ServiceProviderRules.Conflict("Chỉ hồ sơ đang chờ duyệt mới có thể xét duyệt.");
        if (!request.Approved && (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > 300))
            throw ServiceProviderRules.Invalid("reason", "Vui lòng nhập lý do từ chối, tối đa 300 ký tự.");
        if (request.Approved)
        {
            ServiceProviderRules.Validate(ServiceProviderRules.Current(entity));
            if (!entity.Latitude.HasValue || !entity.Longitude.HasValue)
                throw ServiceProviderRules.Invalid("latitude", "Không thể duyệt hồ sơ chưa có đầy đủ tọa độ.");
            // Another profile with the same phone may have been approved while this one waited.
            await access.EnsurePhoneNotTakenAsync(entity, cancellationToken);
        }
        entity.Review(request.Approved, request.Approved ? null : request.Reason!.Trim(), reviewerId, clock.GetUtcNow().UtcDateTime);
        await notifications.EnqueueSystemAsync(entity.UserId,
            request.Approved ? "Hồ sơ doanh nghiệp đã được duyệt" : "Hồ sơ doanh nghiệp bị từ chối",
            request.Approved ? $"Hồ sơ {entity.BusinessName} đã được duyệt." : $"Hồ sơ {entity.BusinessName} bị từ chối: {entity.RejectReason}",
            "ServiceProvider", entity.Id, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return mapper.Map<ServiceProviderResponse>(entity);
    }
}
