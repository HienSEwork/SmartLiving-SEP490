using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>FE-10 UC-46 View Maintenance Requests (resident: own; owner: managed Mini-Houses) (owner: PhucNV).</summary>
[ApiController]
[Tags("Maintenance")]
[Route("api/v1/maintenance/requests")]
[Authorize]
[Authorize(Roles = AppRoles.Resident + "," + AppRoles.Owner + "," + AppRoles.Admin)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
[Produces("application/json")]
public sealed class ListMaintenanceRequestsEndpoint(ListMaintenanceRequestsHandler handler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<MaintenanceRequestSummaryResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle([FromQuery] MaintenanceRequestQuery query, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), query, cancellationToken)));
}
