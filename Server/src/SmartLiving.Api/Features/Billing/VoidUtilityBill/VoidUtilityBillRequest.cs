namespace SmartLiving.Api.Features.Billing;

/// <summary>Why the bill is cancelled (5-300 characters, one line), e.g. a meter index typed wrong.</summary>
public sealed record VoidUtilityBillRequest(string? Reason);
