namespace SmartLiving.Api.Features.Maintenance;

/// <summary>UC-59. <see cref="Outcome"/>: <c>Success</c> or <c>Failed</c>; a failed outcome needs <see cref="FailureReason"/>.</summary>
public sealed record CompleteTaskRequest(
    string? Outcome, string? Result, string? FailureReason, decimal? MaterialCost, decimal? LaborCost);

/// <summary>Multipart body of UC-59. <see cref="Outcome"/>: Success or Failed.</summary>
public sealed class CompleteTaskForm
{
    public string? Outcome { get; set; }
    public string? Result { get; set; }
    public string? FailureReason { get; set; }
    public decimal? MaterialCost { get; set; }
    public decimal? LaborCost { get; set; }
    public IFormFileCollection? Images { get; set; }
}
