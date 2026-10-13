using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Rooms;

/// <summary>FE-04 Delete room: deactivates it so linked history is kept (owner: VinhLT).</summary>
[ApiController]
[Tags("Rooms")]
[Route("api/v1/rooms")]
[Authorize(Roles = AppRoles.OwnerOrAdmin)]
[Produces("application/json")]
public sealed class DeleteRoomEndpoint(DeleteRoomHandler handler) : ControllerBase
{
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Handle(Guid id, CancellationToken cancellationToken)
    {
        await handler.HandleAsync(id, User.GetUserId(), User.IsInRole(AppRoles.Admin), cancellationToken);
        return NoContent();
    }
}
