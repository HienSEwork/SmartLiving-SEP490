using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Extensions;
using SmartLiving.BLL.Constants;
using SmartLiving.BLL.DTOs.Common;
using SmartLiving.BLL.DTOs.Maintenance;
using SmartLiving.BLL.Services.Interfaces;

namespace SmartLiving.Api.Controllers;

/// <summary>FE-12 Maintenance Task Management (UC-55 … UC-59, owner: PhucNV).</summary>
[ApiController]
[Route("api/v1/maintenance/tasks")]
[Authorize(Roles = AppRoles.Technician)]
[Produces("application/json")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
public sealed class MaintenanceTaskController(IMaintenanceTaskService taskService) : ControllerBase
{
    /// <summary>UC-55 View Assigned Tasks (open and finished in the last 30 days).</summary>
    [HttpGet("mine")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<MaintenanceTaskSummaryResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Mine([FromQuery] MaintenanceTaskQuery query, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await taskService.ListMineAsync(User.GetMaintenanceActor(), query, cancellationToken)));

    /// <summary>UC-56 View Task Details.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<MaintenanceTaskDetailResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await taskService.GetAsync(User.GetMaintenanceActor(), id, cancellationToken)));

    /// <summary>UC-57 Accept Maintenance Task.</summary>
    [HttpPost("{id:guid}/accept")]
    [ProducesResponseType(typeof(ApiResponse<MaintenanceTaskDetailResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Accept(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await taskService.AcceptAsync(User.GetMaintenanceActor(), id, cancellationToken), "Task accepted."));

    /// <summary>UC-58 Update Task Progress (multipart form: note and up to 5 photos).</summary>
    [HttpPost("{id:guid}/progress")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(30 * 1024 * 1024)]
    [ProducesResponseType(typeof(ApiResponse<MaintenanceTaskDetailResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Progress(Guid id, [FromForm] TaskProgressForm form, CancellationToken cancellationToken)
    {
        var result = await form.Images.WithUploadsAsync(images =>
            taskService.RecordProgressAsync(User.GetMaintenanceActor(), id, new TaskProgressRequest(form.Note), images, cancellationToken));
        return Ok(ApiResponse.Ok(result, "Progress has been recorded."));
    }

    /// <summary>UC-59 Complete Maintenance Task (multipart form: outcome, result, failure reason, costs and up to 5 photos).</summary>
    [HttpPost("{id:guid}/complete")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(30 * 1024 * 1024)]
    [ProducesResponseType(typeof(ApiResponse<MaintenanceTaskDetailResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Complete(Guid id, [FromForm] CompleteTaskForm form, CancellationToken cancellationToken)
    {
        var request = new CompleteTaskRequest(form.Outcome, form.Result, form.FailureReason, form.MaterialCost, form.LaborCost);
        var result = await form.Images.WithUploadsAsync(images =>
            taskService.CompleteAsync(User.GetMaintenanceActor(), id, request, images, cancellationToken));
        return Ok(ApiResponse.Ok(result, "The task has been completed."));
    }
}

/// <summary>Multipart body of UC-58.</summary>
public sealed class TaskProgressForm
{
    public string? Note { get; set; }
    public IFormFileCollection? Images { get; set; }
}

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
