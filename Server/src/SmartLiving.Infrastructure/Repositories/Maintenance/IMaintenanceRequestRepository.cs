using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>FE-10 / FE-13 data access for <see cref="MaintenanceRequest"/>.</summary>
public interface IMaintenanceRequestRepository : IGenericRepository<MaintenanceRequest>
{
    /// <summary>Highest request number starting with <paramref name="prefix"/> (e.g. <c>YC-2026-</c>), or null.</summary>
    Task<string?> GetLastRequestNoAsync(string prefix, CancellationToken cancellationToken);

    /// <summary>Room, Mini-House, owner and resident of a request, used for data-scope checks (BR-05).</summary>
    Task<MaintenanceRequestScope?> GetScopeAsync(Guid requestId, CancellationToken cancellationToken);

    /// <summary>Requests matching every non-null filter, newest first, with their latest technician (not tracked).</summary>
    Task<IReadOnlyList<MaintenanceRequestRow>> SearchAsync(MaintenanceRequestFilter filter, CancellationToken cancellationToken);
}

/// <summary>Filter of <see cref="IMaintenanceRequestRepository.SearchAsync"/>; null members are ignored.</summary>
public sealed record MaintenanceRequestFilter
{
    /// <summary>Only requests in Mini-Houses owned by this user.</summary>
    public Guid? OwnerId { get; init; }

    /// <summary>Only requests of resident records linked to this user account.</summary>
    public Guid? ResidentUserId { get; init; }

    /// <summary>
    /// With <see cref="ResidentUserId"/>: also the requests that user answers as room head (<see cref="MaintenanceRequestScope"/>),
    /// and <see cref="MaintenanceRequestRow.CanAnswerCost"/> is filled in for that user.
    /// </summary>
    public bool IncludeRoomsPaid { get; init; }

    /// <summary>Only requests that this technician has ever been assigned to.</summary>
    public Guid? TechnicianId { get; init; }

    /// <summary>Only requests that any of these roster entries (one technician login, several owners) has been assigned to.</summary>
    public IReadOnlyCollection<Guid>? TechnicianIds { get; init; }

    public Guid? MiniHouseId { get; init; }
    public Guid? RoomId { get; init; }
    public IReadOnlyCollection<string>? Statuses { get; init; }
    public string? Priority { get; init; }
    public string? Category { get; init; }
    public DateTime? CreatedFrom { get; init; }
    public DateTime? CreatedBefore { get; init; }
}

public sealed record MaintenanceRequestScope(
    Guid RequestId, Guid RoomId, string RoomCode, Guid MiniHouseId, string MiniHouseName, Guid OwnerId,
    Guid ResidentId, string ResidentName, Guid? ResidentUserId, string? ResidentPhone, string OwnerName, string? OwnerPhone,
    Guid? PayerContractId = null, Guid? PayerResidentId = null, Guid? PayerUserId = null, string? PayerName = null)
{
    /// <summary>
    /// Who answers the repair cost the residents are asked to pay: the holder of the room's running contract while they live
    /// in the room and already lived there when the request was sent (the share goes on their monthly due), otherwise the
    /// reporter, who then pays the owner directly. Null when that resident has no login.
    /// </summary>
    public Guid? CostAnswererUserId => PayerContractId is null ? ResidentUserId : PayerUserId;
}

public sealed record MaintenanceRequestRow(
    Guid Id, string RequestNo, Guid RoomId, string RoomCode, Guid MiniHouseId, string MiniHouseName,
    Guid ResidentId, string ResidentName, string Category, string Title, string Description, string Priority,
    string Status, DateTime? PreferredTime, DateTime CreatedAt, DateTime UpdatedAt, DateTime? CompletedAt, DateTime? ClosedAt,
    Guid? TechnicianId, string? TechnicianName, string? TaskProgress, string? Result, string? FailureReason,
    int ReportImageCount, bool HasPendingQuote, decimal? ResidentShareDue, string? CostConsent = null, bool NeedsRepairDate = false,
    bool CanAnswerCost = false, string? ShareDebtorName = null);
