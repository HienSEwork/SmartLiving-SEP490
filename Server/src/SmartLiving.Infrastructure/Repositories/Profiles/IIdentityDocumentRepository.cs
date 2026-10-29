using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-02 data access for <see cref="IdentityDocument"/>.</summary>
public interface IIdentityDocumentRepository : IGenericRepository<IdentityDocument>
{
    /// <summary>Owners whose active residents are linked to the account <paramref name="residentUserId"/>.</summary>
    Task<IReadOnlyList<Guid>> ListManagingOwnerIdsAsync(Guid residentUserId, CancellationToken cancellationToken);

    /// <summary>True when <paramref name="ownerId"/> manages an active resident linked to <paramref name="residentUserId"/>.</summary>
    Task<bool> IsManagedByAsync(Guid ownerId, Guid residentUserId, CancellationToken cancellationToken);

    /// <summary>
    /// Replacement ID cards of the owner's residents (newest first, not tracked), each with the resident's latest
    /// earlier ID card that was not rejected, so the owner can compare them.
    /// </summary>
    Task<IReadOnlyList<IdentityReviewRow>> ListReviewsForOwnerAsync(Guid ownerId, CancellationToken cancellationToken);
}

/// <summary>A replacement ID card to verify, with the card it replaces (null when none is left).</summary>
public sealed record IdentityReviewRow(
    Guid Id, Guid UserId, string ResidentName, string? ResidentPhone, string Status, DateTime UploadedAt,
    DateTime? ReviewedAt, string? RejectReason, Guid? PreviousDocumentId, DateTime? PreviousUploadedAt);
