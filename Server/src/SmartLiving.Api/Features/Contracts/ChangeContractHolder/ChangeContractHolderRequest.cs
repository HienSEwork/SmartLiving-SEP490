namespace SmartLiving.Api.Features.Contracts;

/// <summary>The resident of the room who takes the contract over, and why it changes hands (required, ≤ 200).</summary>
public sealed record ChangeContractHolderRequest(Guid ResidentId, string? Reason);
