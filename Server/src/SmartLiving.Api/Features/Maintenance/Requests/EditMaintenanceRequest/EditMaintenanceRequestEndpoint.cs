using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>FE-10 UC-48 Update Maintenance Request, only while Pending and unassigned (owner: PhucNV).</summary>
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
    [ProducesResponseType(typeof(ApiResponse<MaintenanceRequestDetailResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Handle(Guid id, UpdateMaintenanceRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), id, request, cancellationToken),
            "Your maintenance request has been updated."));
}
