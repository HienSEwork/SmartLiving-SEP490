using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>FE-12 UC-58 Update Task Progress (multipart form: note and up to 5 photos) (owner: PhucNV).</summary>
[ApiController]
[Tags("Maintenance")]
[Route("api/v1/maintenance/tasks")]
[Authorize(Roles = AppRoles.Technician)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
[Produces("application/json")]
public sealed class RecordTaskProgressEndpoint(RecordTaskProgressHandler handler) : ControllerBase
{
    [HttpPost("{id:guid}/progress")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(30 * 1024 * 1024)]
    [ProducesResponseType(typeof(ApiResponse<MaintenanceTaskDetailResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Handle(Guid id, [FromForm] TaskProgressForm form, CancellationToken cancellationToken)
    {
        var result = await form.Images.WithUploadsAsync(images =>
            handler.HandleAsync(User.GetActor(), id, new TaskProgressRequest(form.Note), images, cancellationToken));
        return Ok(ApiResponse.Ok(result, "Progress has been recorded."));
    }
}
