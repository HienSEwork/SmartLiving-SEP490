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
        if (!entity.Latitude.HasValue || !entity.Longitude.HasValue)
            throw ServiceProviderRules.Invalid("latitude", "Vui lòng bổ sung vĩ độ và kinh độ trước khi gửi duyệt.");
        ServiceProviderRules.Validate(ServiceProviderRules.Current(entity));
        entity.SubmitForReview(clock.GetUtcNow().UtcDateTime);
        await access.NotifyAdminsAsync(entity, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return mapper.Map<ServiceProviderResponse>(entity);
    }
}
