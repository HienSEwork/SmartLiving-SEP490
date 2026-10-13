using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;

namespace SmartLiving.Api.Features.Notifications;

/// <summary>FE-19 UC-89 Mark every notification as read (owner: AnNCH).</summary>
[ApiController]
[Tags("Notifications")]
[Route("api/v1/notifications")]
[Authorize]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[Produces("application/json")]
public sealed class MarkAllNotificationsReadEndpoint(MarkAllNotificationsReadHandler handler) : ControllerBase
{
    [HttpPut("read-all")]
    [ProducesResponseType(typeof(ApiResponse<MarkAllReadResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetUserId(), cancellationToken)));
}
