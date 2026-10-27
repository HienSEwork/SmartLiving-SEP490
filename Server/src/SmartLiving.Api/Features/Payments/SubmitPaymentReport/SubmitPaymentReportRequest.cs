namespace SmartLiving.Api.Features.Payments;

/// <summary>A payment the resident reports (pending the owner's confirmation).</summary>
public sealed record SubmitPaymentReportRequest(decimal? Amount, string? Method, string? ReferenceCode, DateTime? PaidAt);
