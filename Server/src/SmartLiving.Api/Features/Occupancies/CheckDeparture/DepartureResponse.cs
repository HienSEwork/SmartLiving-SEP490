namespace SmartLiving.Api.Features.Occupancies;

/// <summary>What the owner has to settle before this person leaves the room (check-out or transfer).</summary>
/// <param name="IsRepresentative">The room needs another representative (BR-23).</param>
/// <param name="Successors">Who can take over, the default choice first; empty when nobody stays.</param>
/// <param name="StayingCount">People who stay in the room or are about to move in.</param>
/// <param name="HeldContract">The room's open contract in this person's name.</param>
/// <param name="UnpaidCount">Dues of this person for the room that are not fully paid.</param>
/// <param name="PendingRepairAmount">Repair costs this person bears that are neither on a due nor collected yet.</param>
public sealed record DepartureResponse(
    bool IsRepresentative,
    IReadOnlyList<DepartureRoommateResponse> Successors,
    int StayingCount,
    HeldContractResponse? HeldContract,
    int UnpaidCount,
    decimal UnpaidAmount,
    decimal PendingRepairAmount);

public sealed record DepartureRoommateResponse(Guid OccupancyId, string ResidentName, DateOnly CheckInDate, string Status);

public sealed record HeldContractResponse(Guid Id, string ContractNo, DateOnly EndDate, string Status);
