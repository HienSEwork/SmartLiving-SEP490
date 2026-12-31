using AutoMapper;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.ServiceProviders;

public sealed class SubmitMyProviderHandler(ServiceProviderAccessService access, IUnitOfWork unitOfWork, IMapper mapper, TimeProvider clock)
{
    public async Task<ServiceProviderResponse> HandleAsync(Guid userId, CancellationToken cancellationToken)
    {
        var entity = await access.GetMineAsync(userId, cancellationToken);
        if (entity.Status is not (ProviderStatus.Draft or ProviderStatus.Rejected))
            throw ServiceProviderRules.Conflict("Chỉ hồ sơ nháp hoặc bị từ chối mới được gửi duyệt.");
        ServiceProviderRules.Validate(ServiceProviderRules.Current(entity));
        // One account may run services in several places, so places and photos are checked with each service, not here.
        if (string.IsNullOrWhiteSpace(entity.Description))
            throw ServiceProviderRules.Invalid("description", "Hãy giới thiệu ngắn bạn cung cấp dịch vụ gì trước khi gửi duyệt.");
        var now = clock.GetUtcNow().UtcDateTime;
        if (entity.Status == ProviderStatus.Rejected && entity.ReviewedAt is { } rejectedAt)
        {
            // A rejected profile must actually be corrected, and not immediately, so a provider cannot flood
            // every administrator with resubmissions of the same content.
            if (entity.UpdatedAt <= rejectedAt)
                throw ServiceProviderRules.Conflict("Hãy chỉnh sửa hồ sơ theo lý do từ chối trước khi gửi duyệt lại.");
            var wait = rejectedAt + ServiceProviderRules.ResubmitCooldown - now;
            if (wait > TimeSpan.Zero)
                throw ServiceProviderRules.Conflict($"Hồ sơ vừa bị từ chối. Bạn có thể gửi duyệt lại sau {Math.Ceiling(wait.TotalMinutes):0} phút nữa.");
        }
        await access.CheckBeforeReviewAsync(entity, cancellationToken);
        entity.SubmitForReview(now);
        await access.NotifyAdminsAsync(entity, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return mapper.Map<ServiceProviderResponse>(entity);
    }
}
