using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>FE-13 UC-60 View Maintenance History (owner: PhucNV).</summary>
[ApiController]
[Tags("Maintenance")]
[Route("api/v1/maintenance/history")]
[Authorize]
[Authorize(Roles = AppRoles.OwnerOrAdmin)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
[Produces("application/json")]
public sealed class ListMaintenanceHistoryEndpoint(ListMaintenanceHistoryHandler handler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<MaintenanceHistoryItemResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle([FromQuery] MaintenanceHistoryQuery query, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), query, cancellationToken)));
}
