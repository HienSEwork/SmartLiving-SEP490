using AutoMapper;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.LocalServices;

public sealed class PublishLocalServiceHandler(LocalServiceAccessService access, IUnitOfWork unitOfWork, IMapper mapper, TimeProvider clock)
{
    public async Task<LocalServiceResponse> HandleAsync(Guid userId, Guid id, bool published, CancellationToken cancellationToken)
    {
        // Unpublishing remains available even while the provider profile awaits re-review.
        var entity = await access.GetOwnedAsync(userId, id, cancellationToken, allowSuspended: !published);
        if (entity.PublishStatus is not (PublishStatus.Published or PublishStatus.Unpublished))
            throw LocalServiceRules.Conflict("Dịch vụ chưa được duyệt, không thể công khai hoặc ẩn theo cách này.");
        if (published)
        {
            var provider = await access.GetOwnProviderAsync(userId, cancellationToken);
            if (provider.Status != ProviderStatus.Approved) throw LocalServiceRules.Conflict("Hồ sơ nhà cung cấp phải được duyệt trước khi công khai.");
            await access.ValidateAsync(LocalServiceRules.Current(entity), entity.ProviderId, entity.Id, cancellationToken);
        }
        if ((entity.PublishStatus == PublishStatus.Published) != published)
        {
            entity.SetPublished(published, clock.GetUtcNow().UtcDateTime);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        return mapper.Map<LocalServiceResponse>(entity);
    }
}
