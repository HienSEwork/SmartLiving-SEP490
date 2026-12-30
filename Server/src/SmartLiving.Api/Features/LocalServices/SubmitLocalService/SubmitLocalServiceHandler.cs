using AutoMapper;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.LocalServices;

public sealed class SubmitLocalServiceHandler(LocalServiceAccessService access, ServicePhotoService photos, IUnitOfWork unitOfWork, IMapper mapper, TimeProvider clock)
{
    public async Task<LocalServiceResponse> HandleAsync(Guid userId, Guid id, CancellationToken cancellationToken)
    {
        var entity = await access.GetOwnedAsync(userId, id, cancellationToken);
        if (entity.PublishStatus is not (PublishStatus.Draft or PublishStatus.Rejected))
            throw LocalServiceRules.Conflict("Chỉ bản nháp hoặc dịch vụ bị từ chối mới được gửi duyệt.");
        await access.EnsureProviderApprovedAsync(entity.ProviderId, cancellationToken);
        await access.ValidateAsync(LocalServiceRules.Current(entity), entity.ProviderId, entity.Id, cancellationToken);
        await photos.EnsureHasPhotoAsync(entity.Id, cancellationToken);
        // A station invited by an owner goes to that owner first; any other station goes straight to the administrators.
        await access.SendToReviewAsync(entity, clock.GetUtcNow().UtcDateTime, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return mapper.Map<LocalServiceResponse>(entity);
    }
}
