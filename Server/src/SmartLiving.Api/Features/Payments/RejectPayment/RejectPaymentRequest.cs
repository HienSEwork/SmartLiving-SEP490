namespace SmartLiving.Api.Features.Payments;

/// <summary>UC-109 reject a pending payment that was not received; the reason is shown to the resident.</summary>
public sealed record RejectPaymentRequest(string? Reason);
