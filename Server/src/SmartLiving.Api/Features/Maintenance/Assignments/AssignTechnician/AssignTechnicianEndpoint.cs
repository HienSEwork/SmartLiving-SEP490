using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>FE-11 UC-52 Assign Technician (owner: PhucNV).</summary>
[ApiController]
[Tags("Maintenance")]
[Route("api/v1/maintenance")]
[Authorize]
[Authorize(Roles = AppRoles.Owner)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
[Produces("application/json")]
public sealed class AssignTechnicianEndpoint(AssignTechnicianHandler handler) : ControllerBase
{
    [HttpPost("requests/{id:guid}/assign")]
    [ProducesResponseType(typeof(ApiResponse<MaintenanceRequestDetailResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(Guid id, AssignTechnicianRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), id, request, cancellationToken),
            "The technician has been assigned."));
}
