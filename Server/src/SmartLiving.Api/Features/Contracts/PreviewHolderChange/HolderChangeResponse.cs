namespace SmartLiving.Api.Features.Contracts;

/// <summary>
/// What changing the holder does before it is done. The new contract runs from <c>StartDate</c> to <c>EndDate</c> on the
/// current terms. <c>BilledUntil</c>: the last day already billed to the old holder, which is why the new contract may
/// start later than the day they left. <c>PendingRepairAmount</c>:
/// repair costs the old holder bears that are not on a due yet. <c>Candidates</c>: people of the room, those living there first.
/// </summary>
public sealed record HolderChangeResponse(
    Guid ContractId,
    string ContractNo,
    string CurrentHolderName,
    DateOnly? HolderLeftOn,
    DateOnly StartDate,
    DateOnly EndDate,
    DateOnly? BilledUntil,
    int UnpaidCount,
    decimal UnpaidAmount,
    decimal PendingRepairAmount,
    IReadOnlyList<HolderCandidate> Candidates);
