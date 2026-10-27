namespace SmartLiving.Api.Features.Maintenance;

/// <summary>
/// UC-59. <see cref="Outcome"/>: <c>Success</c> or <c>Failed</c>; a failed outcome needs <see cref="FailureReason"/>.
/// <see cref="MaterialCost"/> is the optional amount the technician paid for materials (to be reimbursed); labour is
/// decided by the owner on the assessment (UC-64).
/// </summary>
public sealed record CompleteTaskRequest(string? Outcome, string? Result, string? FailureReason, decimal? MaterialCost);

/// <summary>Multipart body of UC-59. <see cref="Outcome"/>: Success or Failed.</summary>
public sealed class CompleteTaskForm
{
    public string? Outcome { get; set; }
    public string? Result { get; set; }
    public string? FailureReason { get; set; }
    public decimal? MaterialCost { get; set; }
    public IFormFileCollection? Images { get; set; }
}
