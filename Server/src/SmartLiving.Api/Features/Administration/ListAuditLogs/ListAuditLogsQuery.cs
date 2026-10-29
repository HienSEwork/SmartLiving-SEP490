namespace SmartLiving.Api.Features.Administration;

/// <summary>UC-96 filters. <see cref="From"/> and <see cref="To"/> are inclusive UTC dates; pages start at 1.</summary>
public sealed record ListAuditLogsQuery(
    string? Action = null,
    string? EntityName = null,
    Guid? ActorId = null,
    string? Search = null,
    DateOnly? From = null,
    DateOnly? To = null,
    int Page = 1,
    int PageSize = 20);
