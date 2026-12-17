using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Repositories;

/// <summary>An ended contract and the last day its rent is charged for.</summary>
public sealed record EndedContract(string ContractNo, DateOnly LastDay);

/// <summary>FE-22 data access for <see cref="RentalContract"/>.</summary>
public interface IContractRepository : IGenericRepository<RentalContract>
{
    /// <summary>BR-47: an Active contract of the room whose period overlaps [startDate, endDate].</summary>
    Task<bool> HasOverlappingActiveAsync(Guid roomId, DateOnly startDate, DateOnly endDate, Guid? excludeId, CancellationToken cancellationToken);

    /// <summary>
    /// BR-48: an ended contract (Expired or Terminated) of the room whose rent is charged on days of the new period.
    /// Its last charged day may be the first day of the next tenant (one leaves, the other arrives).
    /// </summary>
    Task<EndedContract?> FindChargedInAsync(Guid roomId, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken);

    /// <summary>
    /// BR-20: the room has an Active contract. One contract per room names the responsible resident; roommates live
    /// under it (UX_Contracts_ActiveRoom allows a single Active contract per room).
    /// </summary>
    Task<bool> HasActiveForRoomAsync(Guid roomId, CancellationToken cancellationToken);

    /// <summary>BR-20: the contract in force for the room on <paramref name="day"/> (renewed ones run until their end date).</summary>
    Task<RentalContract?> FindCoveringAsync(Guid roomId, DateOnly day, CancellationToken cancellationToken);

    /// <summary>BR-12: some room of the Mini-House has an Active contract (signed, even before the resident moves in).</summary>
    Task<bool> HasActiveForMiniHouseAsync(Guid miniHouseId, CancellationToken cancellationToken);

    /// <summary>Highest sequence used in contract numbers <c>HD-{year}-NNNN</c>; 0 when none.</summary>
    Task<int> MaxSequenceForYearAsync(int year, CancellationToken cancellationToken);
}
