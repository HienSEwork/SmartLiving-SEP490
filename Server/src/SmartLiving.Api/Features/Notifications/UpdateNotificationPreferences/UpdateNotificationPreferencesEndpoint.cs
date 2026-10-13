using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;

namespace SmartLiving.Api.Features.Notifications;

/// <summary>FE-19 UC-90 Configure Notification Preferences (owner: AnNCH).</summary>
[ApiController]
[Tags("Notifications")]
[Route("api/v1/notifications")]
[Authorize]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[Produces("application/json")]
public sealed class UpdateNotificationPreferencesEndpoint(UpdateNotificationPreferencesHandler handler) : ControllerBase
{
    [HttpPut("preferences")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<NotificationPreferenceResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(UpdateNotificationPreferencesRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetUserId(), request, cancellationToken),
            "Your notification preferences have been saved."));
}
