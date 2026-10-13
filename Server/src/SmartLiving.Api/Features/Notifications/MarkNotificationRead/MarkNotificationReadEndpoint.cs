using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;

namespace SmartLiving.Api.Features.Notifications;

/// <summary>FE-19 UC-89 Mark Notification as Read (owner: AnNCH).</summary>
[ApiController]
[Tags("Notifications")]
[Route("api/v1/notifications")]
[Authorize]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[Produces("application/json")]
public sealed class MarkNotificationReadEndpoint(MarkNotificationReadHandler handler) : ControllerBase
{
    [HttpPut("{id:guid}/read")]
    [ProducesResponseType(typeof(ApiResponse<NotificationResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Handle(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetUserId(), id, cancellationToken)));
}
