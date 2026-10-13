namespace SmartLiving.Api.Features.Contracts;

/// <summary>FE-22 read model returned to clients.</summary>
public sealed record ContractResponse(Guid Id, string ContractNo, Guid RoomId, Guid ResidentId, DateOnly StartDate, DateOnly EndDate, decimal MonthlyRent, decimal DepositAmount, int PaymentDueDay, string Status);
