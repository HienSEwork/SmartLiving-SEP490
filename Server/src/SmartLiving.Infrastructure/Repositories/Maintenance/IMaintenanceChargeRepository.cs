namespace SmartLiving.Infrastructure.Repositories;

/// <summary>
/// Repair costs a resident bears (FE-13 assessment, BR-37) as seen by the monthly dues (FE-23): a pending resident share
/// is added to the next new due of the contract for the same room and resident, and follows that due afterwards.
/// Kept here so the Payments feature never depends on the Maintenance feature.
/// </summary>
public interface IMaintenanceChargeRepository
{
    /// <summary>Pending repair charges per contract (each charge counted for one contract only); contracts without any are left out.</summary>
    Task<IReadOnlyDictionary<Guid, decimal>> PendingTotalsAsync(IReadOnlyCollection<Guid> contractIds, CancellationToken cancellationToken);

    /// <summary>
    /// Pending repair charges one person bears for a room: those on a contract they hold, and those they reported that are on
    /// no contract (the room had no room head), which the owner collects directly.
    /// </summary>
    Task<decimal> PendingOfResidentAsync(Guid roomId, Guid residentId, CancellationToken cancellationToken);

    /// <summary>Marks the contract's pending charges as billed on <paramref name="monthlyDueId"/> and returns their total (0 when none).</summary>
    Task<decimal> BillPendingAsync(Guid contractId, Guid monthlyDueId, DateTime now, CancellationToken cancellationToken);

    /// <summary>The due is deleted: its charges become pending again.</summary>
    Task ReleaseAsync(Guid monthlyDueId, CancellationToken cancellationToken);

    /// <summary>The due is paid in full: its charges are collected.</summary>
    Task CollectAsync(Guid monthlyDueId, DateTime now, CancellationToken cancellationToken);
}
