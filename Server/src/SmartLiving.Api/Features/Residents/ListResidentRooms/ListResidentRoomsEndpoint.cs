using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Residents;

/// <summary>FE-05 Rooms a new resident can move into (owner: LocTT, done by HienNN).</summary>
[ApiController]
[Tags("Residents")]
[Route("api/v1/residents/rooms")]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
public sealed class ListResidentRoomsEndpoint(ListResidentRoomsHandler handler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ResidentRoomResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetUserId(), cancellationToken)));
}
