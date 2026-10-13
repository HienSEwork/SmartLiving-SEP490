using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Rooms;

/// <summary>FE-04 Houses the caller may manage rooms of (owner: VinhLT).</summary>
[ApiController]
[Tags("Rooms")]
[Route("api/v1/rooms")]
[Authorize(Roles = AppRoles.OwnerOrAdmin)]
[Produces("application/json")]
public sealed class ListRoomHousesEndpoint(ListRoomHousesHandler handler) : ControllerBase
{
    [HttpGet("houses")]
    public async Task<IActionResult> Handle(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetUserId(), User.IsInRole(AppRoles.Admin), cancellationToken)));
}
