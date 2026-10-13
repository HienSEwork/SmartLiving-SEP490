using AutoMapper;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.LocalServices;

public sealed class UpdateLocalServiceHandler(LocalServiceAccessService access, IUnitOfWork unitOfWork, IMapper mapper, TimeProvider clock)
{
    public async Task<LocalServiceResponse> HandleAsync(Guid userId, Guid id, SaveLocalServiceRequest request, CancellationToken cancellationToken)
    {
        var entity = await access.GetOwnedAsync(userId, id, cancellationToken);
        if (entity.PublishStatus == PublishStatus.Pending) throw LocalServiceRules.Conflict("Dịch vụ đang chờ duyệt, không thể chỉnh sửa.");
        await access.ValidateAsync(request, entity.ProviderId, id, cancellationToken);
        LocalServiceRules.Apply(entity, request, clock.GetUtcNow().UtcDateTime);
        // A material change to a published listing sends it back to review.
        if (entity.PublishStatus == PublishStatus.Pending) await access.NotifyAdminsAsync(entity, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return mapper.Map<LocalServiceResponse>(entity);
    }
}
