using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Rooms;

/// <summary>FE-04 List rooms of the houses the caller manages, optionally of one house (owner: VinhLT).</summary>
[ApiController]
[Tags("Rooms")]
[Route("api/v1/rooms")]
[Authorize(Roles = AppRoles.OwnerOrAdmin)]
[Produces("application/json")]
public sealed class ListRoomsEndpoint(ListRoomsHandler handler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<RoomResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle([FromQuery] Guid? miniHouseId, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetUserId(), User.IsInRole(AppRoles.Admin), miniHouseId, cancellationToken)));
}
