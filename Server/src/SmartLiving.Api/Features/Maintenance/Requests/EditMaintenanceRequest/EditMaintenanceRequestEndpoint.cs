using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>
/// FE-10 UC-48 Update Maintenance Request, only while Pending and unassigned (multipart form: text fields,
/// <c>removeAttachmentIds[]</c> and up to 5 new JPEG/PNG/WebP images of 5 MB) (owner: PhucNV).
/// </summary>
[ApiController]
[Tags("Maintenance")]
[Route("api/v1/maintenance/requests")]
[Authorize]
[Authorize(Roles = AppRoles.Resident)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
[Produces("application/json")]
public sealed class EditMaintenanceRequestEndpoint(EditMaintenanceRequestHandler handler) : ControllerBase
{
    [HttpPut("{id:guid}")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(30 * 1024 * 1024)]
    [ProducesResponseType(typeof(ApiResponse<MaintenanceRequestDetailResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Handle(Guid id, [FromForm] UpdateMaintenanceRequestForm form, CancellationToken cancellationToken)
    {
        var request = new UpdateMaintenanceRequest(form.Category, form.Title, form.Description, form.Priority,
            form.PreferredTime, form.RemoveAttachmentIds);
        var result = await form.Images.WithUploadsAsync(images =>
            handler.HandleAsync(User.GetActor(), id, request, images, cancellationToken));
        return Ok(ApiResponse.Ok(result, "Your maintenance request has been updated."));
    }
}
