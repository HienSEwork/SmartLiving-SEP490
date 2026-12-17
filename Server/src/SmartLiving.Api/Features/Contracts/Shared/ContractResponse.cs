namespace SmartLiving.Api.Features.Contracts;

/// <summary>
/// FE-22 contract with its room, Mini-House and responsible resident. <c>HolderLeft</c>: the contract is Active but its
/// holder no longer lives in the room, so it has to be moved to someone who stays, or ended.
/// </summary>
public sealed record ContractResponse(
    Guid Id,
    string ContractNo,
    Guid MiniHouseId,
    string? MiniHouseName,
    Guid RoomId,
    string? RoomCode,
    Guid ResidentId,
    string? ResidentName,
    string? ResidentPhone,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal MonthlyRent,
    decimal DepositAmount,
    int PaymentDueDay,
    string? Terms,
    string Status,
    Guid? RenewedFromId,
    string? TerminationReason,
    DateTime? TerminatedAt,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    bool HolderLeft = false);

/// <summary>UC-103 one status change of a contract (BR-47), read from the audit log.</summary>
public sealed record ContractHistoryItem(string Action, string? Detail, string? ActorName, DateTime CreatedAt);
