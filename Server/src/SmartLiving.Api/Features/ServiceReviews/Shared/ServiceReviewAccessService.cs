using SmartLiving.Api.Features.Notifications;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.ServiceReviews;

/// <summary>Service lookups, provider scope and administrator notifications shared by the FE-18 review use cases.</summary>
public sealed class ServiceReviewAccessService(
    ILocalServiceRepository localServices,
    IServiceProviderRepository providers,
    IGenericRepository<ServiceReview> reviews,
    IGenericRepository<ServiceReviewImage> images,
    IUserRepository users,
    INotificationService notifications)
{
    /// <summary>A listing that is public now: active, published, and owned by an approved provider.</summary>
    public async Task<LocalService> GetPublishedServiceAsync(Guid serviceId, CancellationToken cancellationToken)
    {
        var service = await localServices.GetByIdAsync(serviceId, cancellationToken)
            ?? throw ServiceReviewRules.NotFound("dịch vụ");
        if (!service.IsActive || service.PublishStatus != PublishStatus.Published)
            throw ServiceReviewRules.Conflict("Dịch vụ hiện không được công khai.");
        var provider = await providers.GetByIdAsync(service.ProviderId, cancellationToken)
            ?? throw ServiceReviewRules.NotFound("nhà cung cấp");
        if (provider.Status != ProviderStatus.Approved)
            throw ServiceReviewRules.Conflict("Dịch vụ hiện không được công khai.");
        return service;
    }

    /// <summary>A review (tracked) of a service that belongs to the signed-in provider; NOT_FOUND for anyone else's.</summary>
    public async Task<(ServiceReview Review, LocalService Service)> GetReviewOfOwnServiceAsync(
        Guid providerUserId, Guid reviewId, CancellationToken cancellationToken)
    {
        var review = await reviews.GetByIdAsync(reviewId, cancellationToken) ?? throw ServiceReviewRules.NotFound("đánh giá");
        var service = await localServices.GetByIdAsync(review.ServiceId, cancellationToken) ?? throw ServiceReviewRules.NotFound("đánh giá");
        var provider = await providers.GetByIdAsync(service.ProviderId, cancellationToken);
        if (provider is null || provider.UserId != providerUserId) throw ServiceReviewRules.NotFound("đánh giá");
        return (review, service);
    }

    /// <summary>A service of the signed-in provider; NOT_FOUND for anyone else's.</summary>
    public async Task<LocalService> GetOwnServiceAsync(Guid providerUserId, Guid serviceId, CancellationToken cancellationToken)
    {
        var service = await localServices.GetByIdAsync(serviceId, cancellationToken) ?? throw ServiceReviewRules.NotFound("dịch vụ");
        var provider = await providers.GetByIdAsync(service.ProviderId, cancellationToken);
        if (provider is null || provider.UserId != providerUserId) throw ServiceReviewRules.NotFound("dịch vụ");
        return service;
    }

    /// <summary>Photo ids of the given reviews, oldest first; reviews without photos are not in the result.</summary>
    public async Task<ILookup<Guid, Guid>> ImageIdsAsync(IReadOnlyCollection<Guid> reviewIds, CancellationToken cancellationToken)
    {
        if (reviewIds.Count == 0) return Enumerable.Empty<Guid>().ToLookup(_ => Guid.Empty, _ => Guid.Empty);
        var found = await images.FindAsync(i => reviewIds.Contains(i.ReviewId), cancellationToken);
        return found.OrderBy(i => i.CreatedAt).ToLookup(i => i.ReviewId, i => i.Id);
    }

    /// <summary>Queues a message for every active administrator (committed by the caller).</summary>
    public async Task NotifyAdminsAsync(string title, string content, string referenceType, Guid referenceId, CancellationToken cancellationToken)
    {
        foreach (var admin in await users.FindAsync(u => u.Role == AppRoles.Admin && u.Status == UserStatus.Active, cancellationToken))
            await notifications.EnqueueSystemAsync(admin.Id, title, content, referenceType, referenceId, cancellationToken);
    }
}
