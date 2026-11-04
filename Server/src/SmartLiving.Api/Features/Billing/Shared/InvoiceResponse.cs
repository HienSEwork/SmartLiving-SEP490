namespace SmartLiving.Api.Features.Billing;

/// <summary>FE-09 UC-44: a utility bill of a room and period with its lines (usage, rate, amount).</summary>
public sealed record InvoiceResponse(
    Guid Id,
    string InvoiceNo,
    Guid RoomId,
    string RoomCode,
    Guid MiniHouseId,
    string MiniHouseName,
    string? ResidentName,
    string PeriodMonth,
    decimal TotalAmount,
    DateOnly DueDate,
    string Status,
    DateTime? IssuedAt,
    IReadOnlyList<InvoiceLineResponse> Lines);

/// <summary>One line: old → new index of the meter, consumption, unit, rate and amount (index fields null for other lines).</summary>
public sealed record InvoiceLineResponse(
    string ItemType,
    string Description,
    string? PeriodMonth,
    decimal? PreviousIndex,
    decimal? CurrentIndex,
    decimal Quantity,
    string Unit,
    decimal UnitPrice,
    decimal Amount);

/// <summary>
/// UC-41 / UC-42: the utility charges of a room for a period before the bill is generated. <see cref="Status"/> is
/// Ready, Billed (bill already issued), NoReadings, MissingReading, MissingRate or NoResident, with the reason.
/// </summary>
public sealed record RoomChargeResponse(
    Guid RoomId,
    string RoomCode,
    Guid MiniHouseId,
    string MiniHouseName,
    string? ResidentName,
    string PeriodMonth,
    string Status,
    string? Reason,
    IReadOnlyList<InvoiceLineResponse> Lines,
    decimal TotalAmount,
    Guid? InvoiceId,
    string? InvoiceNo);

/// <summary>Result of generating the bills of a period: the bills issued and the rooms skipped with the reason.</summary>
public sealed record GenerateBillsResponse(string PeriodMonth, IReadOnlyList<InvoiceResponse> Created, IReadOnlyList<SkippedBillResponse> Skipped);

/// <summary>A room that did not get a bill, and why.</summary>
public sealed record SkippedBillResponse(Guid RoomId, string RoomCode, string MiniHouseName, string Status, string Reason);

/// <summary>
/// UC-39 / UC-40: price of electricity or water of a Mini-House, the one in force this month and, when already set,
/// the next one with the month it starts (<c>yyyy-MM</c>). Prices are null while none is set.
/// </summary>
public sealed record UtilityRateResponse(
    Guid MiniHouseId,
    string MiniHouseName,
    string UtilityType,
    string Unit,
    decimal? CurrentPrice,
    string? CurrentFrom,
    decimal? UpcomingPrice,
    string? UpcomingFrom);
