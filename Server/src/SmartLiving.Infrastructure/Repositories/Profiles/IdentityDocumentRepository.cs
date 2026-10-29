using Microsoft.EntityFrameworkCore;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

public sealed class IdentityDocumentRepository(SmartLivingDbContext context)
    : GenericRepository<IdentityDocument>(context), IIdentityDocumentRepository
{
    public async Task<IReadOnlyList<Guid>> ListManagingOwnerIdsAsync(Guid residentUserId, CancellationToken cancellationToken) =>
        await Context.Residents.AsNoTracking()
            .Where(r => r.UserId == residentUserId && r.Status == ActiveStatus.Active)
            .Select(r => r.OwnerId)
            .Distinct()
            .ToListAsync(cancellationToken);

    public Task<bool> IsManagedByAsync(Guid ownerId, Guid residentUserId, CancellationToken cancellationToken) =>
        Context.Residents.AnyAsync(r => r.OwnerId == ownerId && r.UserId == residentUserId && r.Status == ActiveStatus.Active,
            cancellationToken);

    public async Task<IReadOnlyList<IdentityReviewRow>> ListReviewsForOwnerAsync(Guid ownerId, CancellationToken cancellationToken)
    {
        var managed = Context.Residents.AsNoTracking()
            .Where(r => r.OwnerId == ownerId && r.Status == ActiveStatus.Active && r.UserId != null);
        var reviews = await (
                from doc in Set.AsNoTracking()
                join resident in managed on doc.UserId equals resident.UserId
                where doc.RequiresReview && doc.DocType == IdentityDocumentType.IdCard
                select new { doc.Id, doc.UserId, resident.FullName, resident.Phone, doc.Status, doc.UploadedAt, doc.ReviewedAt, doc.RejectReason })
            .ToListAsync(cancellationToken);
        if (reviews.Count == 0)
        {
            return [];
        }

        // Earlier ID cards of the same residents, to show next to the new one.
        var userIds = reviews.Select(r => r.UserId).Distinct().ToList();
        var cards = await Set.AsNoTracking()
            .Where(d => userIds.Contains(d.UserId) && d.DocType == IdentityDocumentType.IdCard && d.Status != IdentityDocumentStatus.Rejected)
            .Select(d => new { d.Id, d.UserId, d.UploadedAt })
            .ToListAsync(cancellationToken);

        return reviews
            .GroupBy(r => r.Id).Select(g => g.First())     // a resident linked to two of the owner's houses appears once
            .Select(r =>
            {
                var previous = cards.Where(c => c.UserId == r.UserId && c.UploadedAt < r.UploadedAt).MaxBy(c => c.UploadedAt);
                return new IdentityReviewRow(r.Id, r.UserId, r.FullName, r.Phone, r.Status, r.UploadedAt, r.ReviewedAt,
                    r.RejectReason, previous?.Id, previous?.UploadedAt);
            })
            .OrderByDescending(r => r.Status == IdentityDocumentStatus.Uploaded).ThenByDescending(r => r.UploadedAt)
            .ToList();
    }
}
