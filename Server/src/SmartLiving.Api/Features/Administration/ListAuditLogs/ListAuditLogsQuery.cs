namespace SmartLiving.Api.Features.Administration;

/// <summary>
/// UC-96 filters. <see cref="From"/> and <see cref="To"/> are inclusive Vietnam dates, as the log is shown; pages start at 1.
/// <see cref="HideSessionRefresh"/> leaves out the routine TOKEN_REFRESH rows unless that action is asked for.
/// </summary>
public sealed record ListAuditLogsQuery(
    string? Action = null,
    string? EntityName = null,
    Guid? ActorId = null,
    string? Search = null,
    DateOnly? From = null,
    DateOnly? To = null,
    bool HideSessionRefresh = false,
    int Page = 1,
    int PageSize = 20);
