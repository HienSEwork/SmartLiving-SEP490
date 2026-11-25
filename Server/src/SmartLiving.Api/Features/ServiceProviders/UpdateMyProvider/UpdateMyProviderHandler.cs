using AutoMapper;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.ServiceProviders;

public sealed class UpdateMyProviderHandler(ServiceProviderAccessService access, IUnitOfWork unitOfWork, IMapper mapper, TimeProvider clock)
{
    public async Task<ServiceProviderResponse> HandleAsync(Guid userId, SaveProviderProfileRequest request, CancellationToken cancellationToken)
    {
        ServiceProviderRules.Validate(request);
        var entity = await access.GetMineAsync(userId, cancellationToken);
        if (entity.Status is ProviderStatus.Pending or ProviderStatus.Suspended)
            throw ServiceProviderRules.Conflict("Không thể sửa hồ sơ đang chờ duyệt hoặc đã ngừng hoạt động.");
        if (entity.Status == ProviderStatus.Approved && (!request.Latitude.HasValue || !request.Longitude.HasValue))
            throw ServiceProviderRules.Invalid("latitude", "Hồ sơ đã duyệt phải giữ đầy đủ tọa độ.");
        ServiceProviderRules.Apply(entity, request, clock.GetUtcNow().UtcDateTime);
        if (entity.Status == ProviderStatus.Pending)
        {
            // A material edit of an approved profile goes straight back to review, so it gets the same checks as a submission.
            await access.CheckBeforeReviewAsync(entity, cancellationToken);
            await access.NotifyAdminsAsync(entity, cancellationToken);
        }
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return mapper.Map<ServiceProviderResponse>(entity);
    }
}
