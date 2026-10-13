using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>FE-11 UC-50 View Pending Maintenance Requests: unassigned requests of managed Mini-Houses (owner: PhucNV).</summary>
[ApiController]
[Tags("Maintenance")]
[Route("api/v1/maintenance")]
[Authorize]
[Authorize(Roles = AppRoles.OwnerOrAdmin)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
[Produces("application/json")]
public sealed class GetMaintenanceBoardEndpoint(GetMaintenanceBoardHandler handler) : ControllerBase
{
    [HttpGet("board")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<MaintenanceRequestSummaryResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle([FromQuery] MaintenanceBoardQuery query, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), query, cancellationToken)));
}
