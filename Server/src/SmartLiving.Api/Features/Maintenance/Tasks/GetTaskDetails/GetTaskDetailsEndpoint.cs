using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>FE-12 UC-56 View Task Details (owner: PhucNV).</summary>
[ApiController]
[Tags("Maintenance")]
[Route("api/v1/maintenance/tasks")]
[Authorize(Roles = AppRoles.Technician)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
[Produces("application/json")]
public sealed class GetTaskDetailsEndpoint(GetTaskDetailsHandler handler) : ControllerBase
{
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<MaintenanceTaskDetailResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), id, cancellationToken)));
}
