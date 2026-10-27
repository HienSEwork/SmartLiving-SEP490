namespace SmartLiving.Api.Features.Administration;

/// <summary>UC-92 filters: free text on email and name, exact role and status.</summary>
public sealed record ListUsersQuery(string? Search = null, string? Role = null, string? Status = null);
