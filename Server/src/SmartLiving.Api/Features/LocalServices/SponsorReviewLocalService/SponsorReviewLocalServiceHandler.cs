using AutoMapper;
using SmartLiving.Api.Features.Notifications;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.LocalServices;

/// <summary>The sponsoring owner's decision; <see cref="Reason"/> is required when declining.</summary>
public sealed record SponsorReviewLocalServiceRequest(bool Approved, string? Reason);

/// <summary>
/// FE-18: the owner who invited a station (FE-17) confirms one of its listings, which then goes to the administrators,
/// or declines it with a reason the station is told. Only listings of stations this owner invited can be decided.
/// </summary>
public sealed class SponsorReviewLocalServiceHandler(
    LocalServiceAccessService access,
    IServiceProviderRepository providers,
    INotificationService notifications,
    IUnitOfWork unitOfWork,
    IMapper mapper,
    TimeProvider clock)
{
    public async Task<LocalServiceResponse> HandleAsync(Guid id, Guid ownerId, SponsorReviewLocalServiceRequest request, CancellationToken cancellationToken)
    {
        var entity = await access.GetListingAsync(id, cancellationToken);
        var provider = await providers.GetByIdAsync(entity.ProviderId, cancellationToken);
        if (provider is null || provider.InvitedBy != ownerId) throw BusinessException.NotFound("local service");
        if (!entity.IsActive || entity.PublishStatus != PublishStatus.AwaitingSponsor)
            throw LocalServiceRules.Conflict("Chỉ dịch vụ đang chờ bạn xác nhận mới có thể xác nhận hoặc từ chối.");
        var reason = LocalServiceRules.Clean(request.Reason);
        if (!request.Approved && (reason is null || reason.Length > 300))
            throw LocalServiceRules.Invalid("reason", "Nhập lý do từ chối, tối đa 300 ký tự.");
        entity.SponsorReview(request.Approved, reason, ownerId, clock.GetUtcNow().UtcDateTime);
        if (request.Approved)
            await access.NotifyAdminsAsync(entity, cancellationToken);
        else
            await notifications.EnqueueSystemAsync(provider.UserId, "Chủ trọ chưa xác nhận dịch vụ",
                $"Chủ trọ giới thiệu trạm của bạn chưa xác nhận dịch vụ {entity.Name}: {reason}. Hãy chỉnh sửa rồi gửi duyệt lại.",
                "LocalService", entity.Id, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return mapper.Map<LocalServiceResponse>(entity);
    }
}
