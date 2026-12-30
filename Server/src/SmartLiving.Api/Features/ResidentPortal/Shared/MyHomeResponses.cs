namespace SmartLiving.Api.Features.ResidentPortal;

/// <summary>
/// The resident's room, contract and what is still to pay. Someone who moved out keeps their account: <c>RoomCode</c> is
/// null and the <c>Last…</c> fields tell where they lived and until when.
/// </summary>
public sealed record MyHomeResponse(
    string FullName, string? RoomCode, string? MiniHouseName, string? MiniHouseAddress, string? StayStatus,
    DateOnly? CheckInDate, bool IsRepresentative, string? ContractNo, string? ContractStatus, DateOnly? ContractEndDate,
    decimal? MonthlyRent, decimal? DepositAmount, int UnpaidCount, int OverdueCount, decimal UnpaidAmount, DateOnly? NextDueDate,
    string? LastRoomCode = null, string? LastMiniHouseName = null, DateOnly? LeftOn = null);

public sealed record MyPaymentResponse(Guid Id, decimal Amount, string Method, string? ReferenceCode, DateTime PaidAt, string Status);

/// <summary>Monthly amount due of one of the resident's contracts: rent plus utilities, with its payments.</summary>
public sealed record MyDueResponse(
    Guid Id, string PeriodMonth, string RoomCode, string ContractNo, decimal RentAmount, decimal UtilityAmount,
    decimal OtherAmount, decimal TotalAmount, decimal PaidAmount, decimal RemainingAmount, DateOnly DueDate, string Status,
    IReadOnlyList<MyPaymentResponse> Payments);

public sealed record MyMeterReadingResponse(
    Guid Id, string RoomCode, string UtilityType, string PeriodMonth, decimal PreviousIndex, decimal CurrentIndex, decimal Consumption);

public sealed record MyInvoiceItemResponse(string ItemType, string Description, decimal Quantity, decimal UnitPrice, decimal Amount);

public sealed record MyInvoiceResponse(
    Guid Id, string InvoiceNo, string RoomCode, string PeriodMonth, decimal TotalAmount, DateOnly DueDate, string Status,
    IReadOnlyList<MyInvoiceItemResponse> Items);

/// <summary>Electricity and water: meter readings of the resident's room and the utility bills issued for it.</summary>
public sealed record MyUtilitiesResponse(
    IReadOnlyList<MyMeterReadingResponse> Readings, IReadOnlyList<MyInvoiceResponse> Invoices);
