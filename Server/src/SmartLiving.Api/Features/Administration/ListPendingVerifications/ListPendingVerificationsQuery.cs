namespace SmartLiving.Api.Features.Administration;

/// <summary>UC-95 queue filters: <see cref="Type"/> is MiniHouse or ServiceProvider (both when empty); pages start at 1.</summary>
public sealed record ListPendingVerificationsQuery(string? Type = null, int Page = 1, int PageSize = 20);

/// <summary>A Mini-House or service provider profile waiting for an administrator decision (UC-95).</summary>
public sealed record PendingVerificationResponse(
    string Type,
    Guid Id,
    string Name,
    string Address,
    Guid OwnerUserId,
    string? OwnerName,
    string? OwnerEmail,
    DateTime SubmittedAt,
    int WaitingDays,
    int DocumentCount);

public sealed record PendingVerificationPage(IReadOnlyList<PendingVerificationResponse> Items, int Page, int PageSize, int Total);

/// <summary>Kinds of file reviewed in UC-95; the value is also the AuditLogs.EntityName of the decision.</summary>
public static class VerificationType
{
    public const string MiniHouse = "MiniHouse";
    public const string ServiceProvider = "ServiceProvider";
}
