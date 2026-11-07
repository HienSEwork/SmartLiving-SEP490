namespace SmartLiving.Api.Features.Payments;

/// <summary>Why a wrong due is removed (5-300 characters, one line); kept in the audit log and told to the resident.</summary>
public sealed record DeleteDueRequest(string? Reason);
