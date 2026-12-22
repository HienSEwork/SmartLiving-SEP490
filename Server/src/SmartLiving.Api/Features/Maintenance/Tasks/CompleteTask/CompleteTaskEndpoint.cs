using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>FE-12 UC-59 Complete Maintenance Task (multipart form: outcome, result, failure code and detail, and up to 5 photos, including receipts) (owner: PhucNV).</summary>
[ApiController]
[Tags("Maintenance")]
[Route("api/v1/maintenance/tasks")]
[Authorize(Roles = AppRoles.Technician)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
[Produces("application/json")]
public sealed class CompleteTaskEndpoint(CompleteTaskHandler handler) : ControllerBase
{
    [HttpPost("{id:guid}/complete")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(30 * 1024 * 1024)]
    [ProducesResponseType(typeof(ApiResponse<MaintenanceTaskDetailResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Handle(Guid id, [FromForm] CompleteTaskForm form, CancellationToken cancellationToken)
    {
        var request = new CompleteTaskRequest(form.Outcome, form.Result, form.FailureCode, form.FailureReason);
        var result = await form.Images.WithUploadsAsync(images =>
            handler.HandleAsync(User.GetActor(), id, request, images, cancellationToken));
        return Ok(ApiResponse.Ok(result, "The task has been completed."));
    }
}
