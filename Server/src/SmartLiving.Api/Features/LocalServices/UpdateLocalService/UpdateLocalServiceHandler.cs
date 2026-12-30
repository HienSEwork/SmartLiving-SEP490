using AutoMapper;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.LocalServices;

public sealed class UpdateLocalServiceHandler(LocalServiceAccessService access, ServicePhotoService photos, IUnitOfWork unitOfWork, IMapper mapper, TimeProvider clock)
{
    public async Task<LocalServiceResponse> HandleAsync(Guid userId, Guid id, SaveLocalServiceRequest request, CancellationToken cancellationToken)
    {
        var entity = await access.GetOwnedAsync(userId, id, cancellationToken);
        if (entity.PublishStatus is PublishStatus.Pending or PublishStatus.AwaitingSponsor)
            throw LocalServiceRules.Conflict("Dịch vụ đang chờ xác nhận hoặc chờ duyệt, không thể chỉnh sửa.");
        await access.ValidateAsync(request, entity.ProviderId, id, cancellationToken);
        var now = clock.GetUtcNow().UtcDateTime;
        LocalServiceRules.Apply(entity, request, now);
        await photos.ApplyAsync(entity, request.PhotoIds, now, cancellationToken);
        // A material change to a published listing sends it back to review, through the sponsoring owner when there is one.
        if (entity.PublishStatus == PublishStatus.Pending) await access.SendToReviewAsync(entity, now, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return mapper.Map<LocalServiceResponse>(entity);
    }
}
