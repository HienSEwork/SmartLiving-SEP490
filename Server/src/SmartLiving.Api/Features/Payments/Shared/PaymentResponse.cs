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
    string TransferNote,
    DateTime? LastRemindedAt,
    int RentDays,          // days of the period the contract covers: rent of a partial month is charged for those days only
    int DaysInPeriod);

/// <summary>
/// A due with every payment recorded against it (UC-107 detail, result of the payment use cases), the bank
/// account of its Mini-House the resident transfers to (null while the owner has not set one) and the lines of the
/// electricity and water bill it charges (empty when the due has no utilities).
/// </summary>
public sealed record DueDetailResponse(
    DueResponse Due,
    IReadOnlyList<PaymentResponse> Payments,
    PaymentAccountResponse? ReceivingAccount,
    IReadOnlyList<UtilityLineResponse> UtilityLines);

/// <summary>
/// One electricity or water line of a due: old and new meter index of the period, consumption (kWh / m³), unit price
/// and amount. Index fields are null for a line that is not a meter reading.
/// </summary>
public sealed record UtilityLineResponse(
    string UtilityType,
    string Description,
    string? PeriodMonth,
    decimal? PreviousIndex,
    decimal? CurrentIndex,
    decimal Quantity,
    decimal UnitPrice,
    decimal Amount);

/// <summary>Bank account of a Mini-House shown to its residents; <see cref="Configured"/> is false until the owner sets it.</summary>
public sealed record PaymentAccountResponse(
    Guid MiniHouseId,
    string MiniHouseName,
    bool Configured,
    string? BankName,
    string? AccountNumber,
    string? AccountHolder,
    string? Note,
    DateTime? UpdatedAt);

/// <summary>Result of reminding residents about their dues.</summary>
public sealed record RemindDuesResponse(int RemindedCount, int SkippedCount);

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
    string? ConfirmedByName,
    string? RejectReason,
    string? ReceiptNo); // receipt of a confirmed payment, e.g. "PT-20261027-1A2B3C4D"; null otherwise

/// <summary>Result of generating the dues of a billing period.</summary>
public sealed record GenerateDuesResponse(
    string PeriodMonth,
    int CreatedCount,
    IReadOnlyList<DueResponse> Created,
    IReadOnlyList<DueResponse> Updated,  // existing dues that got the electricity and water added
    IReadOnlyList<SkippedDueResponse> Skipped,
    IReadOnlyList<string> Warnings);     // created but worth checking: meters not read yet, due date already passed

/// <summary>
/// What generating the dues of a period will do for one contract (<see cref="Action"/>: Create, AddUtilities or Skip):
/// rent of <see cref="RentDays"/> / <see cref="DaysInPeriod"/> days (null when the due already exists), the utility bill
/// it charges, the total and the due date, with a note when something is worth checking. <see cref="OtherAmount"/> =
/// repair costs the resident bears that the new due will carry (FE-13), included in <see cref="TotalAmount"/>.
/// </summary>
public sealed record DuePreviewResponse(
    string ContractNo,
    string RoomCode,
    string MiniHouseName,
    string ResidentName,
    string Action,
    decimal? RentAmount,
    int RentDays,
    int DaysInPeriod,
    decimal UtilityAmount,
    string? InvoiceNo,
    decimal TotalAmount,
    DateOnly DueDate,
    string? Note,
    decimal OtherAmount = 0);

/// <summary>A contract that did not get a due, and why.</summary>
public sealed record SkippedDueResponse(string ContractNo, string RoomCode, string MiniHouseName, string Reason);
