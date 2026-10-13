using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;

namespace SmartLiving.Api.Features.Notifications;

/// <summary>FE-19 UC-88 View Notifications of the signed-in user, newest first (owner: AnNCH).</summary>
[ApiController]
[Tags("Notifications")]
[Route("api/v1/notifications")]
[Authorize]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[Produces("application/json")]
public sealed class ListNotificationsEndpoint(ListNotificationsHandler handler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<NotificationResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle([FromQuery] bool unreadOnly, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetUserId(), unreadOnly, cancellationToken)));
}
