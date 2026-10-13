namespace SmartLiving.Api.Features.Maintenance;

/// <summary>UC-45. <see cref="RoomId"/> may be omitted when the resident occupies exactly one room.</summary>
public sealed record CreateMaintenanceRequest(
    Guid? RoomId, string? Category, string? Title, string? Description, string? Priority, DateTime? PreferredTime,
    Guid? AiDiagnosisId);

/// <summary>Multipart body of UC-45.</summary>
public sealed class CreateMaintenanceRequestForm
{
    public Guid? RoomId { get; set; }
    public string? Category { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? Priority { get; set; }
    public DateTime? PreferredTime { get; set; }
    public Guid? AiDiagnosisId { get; set; }
    public IFormFileCollection? Images { get; set; }
}
