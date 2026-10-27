namespace SmartLiving.Api.Features.Payments;

/// <summary>
/// FE-23 UC-107: amount due for a contract and billing period. <see cref="PendingAmount"/> is what the resident
/// reported but the owner has not confirmed yet; <see cref="PayableAmount"/> = outstanding − pending.
/// </summary>
public sealed record DueResponse(
    Guid Id,
    string PeriodMonth,
    string ContractNo,
    Guid MiniHouseId,
    string MiniHouseName,
    Guid RoomId,
    string RoomCode,
    string ResidentName,
    decimal RentAmount,
    decimal UtilityAmount,
    decimal OtherAmount,
    decimal TotalAmount,
    decimal PaidAmount,
    decimal PendingAmount,
    decimal OutstandingAmount,
    decimal PayableAmount,
    DateOnly DueDate,
    int DaysOverdue,
    string Status,
    string TransferNote);

/// <summary>A due with every payment recorded against it (UC-107 detail, result of the payment use cases).</summary>
public sealed record DueDetailResponse(DueResponse Due, IReadOnlyList<PaymentResponse> Payments);

/// <summary>FE-23 UC-110: one payment event. Only confirmed payments count towards the paid amount.</summary>
public sealed record PaymentResponse(
    Guid Id,
    Guid MonthlyDueId,
    string PeriodMonth,
    Guid MiniHouseId,
    string MiniHouseName,
    string RoomCode,
    string ResidentName,
    decimal Amount,
    string Method,
    string? ReferenceCode,
    bool HasEvidence,
    bool ReportedByResident,
    DateTime PaidAt,
    string Status,
    DateTime? ConfirmedAt,
    string? RejectReason);

/// <summary>Result of generating the dues of a billing period.</summary>
public sealed record GenerateDuesResponse(string PeriodMonth, int CreatedCount, IReadOnlyList<DueResponse> Created, IReadOnlyList<SkippedDueResponse> Skipped);

/// <summary>A contract that did not get a due, and why.</summary>
public sealed record SkippedDueResponse(string ContractNo, string RoomCode, string MiniHouseName, string Reason);
