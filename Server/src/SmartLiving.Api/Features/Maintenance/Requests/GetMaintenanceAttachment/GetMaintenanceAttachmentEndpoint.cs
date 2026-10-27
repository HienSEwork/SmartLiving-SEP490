using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>FE-10 UC-47 Photo of a maintenance request, for the same viewers as its details (owner: PhucNV).</summary>
[ApiController]
[Tags("Maintenance")]
[Route("api/v1/maintenance/requests")]
[Authorize]
[Authorize(Roles = AppRoles.Resident + "," + AppRoles.Owner + "," + AppRoles.Admin + "," + AppRoles.Technician)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[Produces("application/json")]
public sealed class GetMaintenanceAttachmentEndpoint(GetMaintenanceAttachmentHandler handler) : ControllerBase
{
    [HttpGet("{id:guid}/attachments/{attachmentId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Handle(Guid id, Guid attachmentId, CancellationToken cancellationToken)
    {
        var file = await handler.HandleAsync(User.GetActor(), id, attachmentId, cancellationToken);
        Response.Headers.CacheControl = "private, max-age=300";
        return File(file.Content, file.ContentType);
    }
}
