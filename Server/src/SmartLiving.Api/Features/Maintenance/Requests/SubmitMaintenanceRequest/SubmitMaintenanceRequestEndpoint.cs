using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>FE-10 UC-45 Create Maintenance Request (multipart form, up to 5 JPEG/PNG/WebP images of 5 MB) (owner: PhucNV).</summary>
[ApiController]
[Tags("Maintenance")]
[Route("api/v1/maintenance/requests")]
[Authorize]
[Authorize(Roles = AppRoles.Resident)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
[Produces("application/json")]
public sealed class SubmitMaintenanceRequestEndpoint(SubmitMaintenanceRequestHandler handler) : ControllerBase
{
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(30 * 1024 * 1024)]
    [ProducesResponseType(typeof(ApiResponse<MaintenanceRequestDetailResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Handle([FromForm] CreateMaintenanceRequestForm form, CancellationToken cancellationToken)
    {
        var request = new CreateMaintenanceRequest(form.RoomId, form.Category, form.Title, form.Description, form.Priority,
            form.PreferredTime, form.AiDiagnosisId);
        var result = await form.Images.WithUploadsAsync(images =>
            handler.HandleAsync(User.GetActor(), request, images, cancellationToken));
        return StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(result, "Your maintenance request has been submitted."));
    }
}
