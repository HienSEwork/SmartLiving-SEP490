namespace SmartLiving.Api.Features.Contracts;

public sealed record CreateContractRequest(
    Guid RoomId,
    Guid ResidentId,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal MonthlyRent,
    decimal DepositAmount,
    int PaymentDueDay,
    string? Terms = null);
