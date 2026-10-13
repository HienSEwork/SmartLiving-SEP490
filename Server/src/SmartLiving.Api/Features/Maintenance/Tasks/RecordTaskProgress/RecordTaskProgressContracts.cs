namespace SmartLiving.Api.Features.Maintenance;

/// <summary>UC-58.</summary>
public sealed record TaskProgressRequest(string? Note);

/// <summary>Multipart body of UC-58.</summary>
public sealed class TaskProgressForm
{
    public string? Note { get; set; }
    public IFormFileCollection? Images { get; set; }
}
