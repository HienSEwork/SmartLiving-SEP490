using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Api.Features.ServiceReviews;

/// <summary>Stores that a resident called or chatted with a service through the app: the proof needed to review it.</summary>
public sealed class RecordServiceContactHandler(
    ServiceReviewAccessService access,
    IGenericRepository<ServiceContact> contacts,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    public async Task<RecordServiceContactResponse> HandleAsync(Guid userId, Guid serviceId, RecordServiceContactRequest request, CancellationToken cancellationToken)
    {
        if (request.Channel is not (ContactChannel.Call or ContactChannel.Chat))
            throw ServiceReviewRules.Invalid("channel", "Kênh liên hệ chỉ là Call hoặc Chat.");
        await access.GetPublishedServiceAsync(serviceId, cancellationToken);
        var now = clock.GetUtcNow().UtcDateTime;
        var since = now - ServiceReviewRules.ContactDedupWindow;
        // A repeated tap within a few minutes is the same contact.
        var recent = (await contacts.FindAsync(c => c.ServiceId == serviceId && c.UserId == userId && c.Channel == request.Channel && c.CreatedAt >= since, cancellationToken))
            .OrderByDescending(c => c.CreatedAt).FirstOrDefault();
        if (recent is not null) return new RecordServiceContactResponse(recent.Id, recent.CreatedAt);
        var contact = new ServiceContact(Guid.NewGuid(), serviceId, userId, request.Channel, now);
        await contacts.AddAsync(contact, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new RecordServiceContactResponse(contact.Id, contact.CreatedAt);
    }
}
