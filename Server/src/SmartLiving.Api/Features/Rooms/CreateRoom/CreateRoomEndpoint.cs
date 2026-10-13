using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Rooms;

/// <summary>FE-04 Create room (owner: VinhLT).</summary>
[ApiController]
[Tags("Rooms")]
[Route("api/v1/rooms")]
[Authorize(Roles = AppRoles.OwnerOrAdmin)]
[Produces("application/json")]
public sealed class CreateRoomEndpoint(CreateRoomHandler handler) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<RoomResponse>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Handle(CreateRoomRequest request, CancellationToken cancellationToken)
    {
        var room = await handler.HandleAsync(request, User.GetUserId(), User.IsInRole(AppRoles.Admin), cancellationToken);
        return CreatedAtAction(nameof(GetRoomByIdEndpoint.Handle), nameof(GetRoomByIdEndpoint), new { id = room.Id }, ApiResponse.Ok(room));
    }
}
