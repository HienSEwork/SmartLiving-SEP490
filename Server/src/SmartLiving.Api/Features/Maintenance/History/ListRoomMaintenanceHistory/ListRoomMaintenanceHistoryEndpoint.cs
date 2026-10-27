using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>
/// FE-13 UC-62 View Room and Equipment Maintenance History; <c>category</c> narrows to one equipment type. Owners see their
/// rooms, residents the room they occupy, technicians the rooms they were assigned work in (owner: PhucNV).
/// </summary>
[ApiController]
[Tags("Maintenance")]
[Route("api/v1/maintenance/history")]
[Authorize]
[Authorize(Roles = AppRoles.OwnerOrAdmin + "," + AppRoles.Resident + "," + AppRoles.Technician)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
[Produces("application/json")]
public sealed class ListRoomMaintenanceHistoryEndpoint(ListRoomMaintenanceHistoryHandler handler) : ControllerBase
{
    [HttpGet("/api/v1/rooms/{id:guid}/maintenance-history")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<MaintenanceHistoryItemResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(Guid id, [FromQuery] string? category, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), id, category, cancellationToken)));
}
