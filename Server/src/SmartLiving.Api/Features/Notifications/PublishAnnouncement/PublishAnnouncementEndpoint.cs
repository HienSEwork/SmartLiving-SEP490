using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Notifications;

/// <summary>FE-19 UC-91 Publish Building Announcement to the current residents of one of your Mini-Houses (owner: AnNCH).</summary>
[ApiController]
[Tags("Notifications")]
[Route("api/v1/notifications")]
[Authorize]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[Produces("application/json")]
public sealed class PublishAnnouncementEndpoint(PublishAnnouncementHandler handler) : ControllerBase
{
    [HttpPost("announcements")]
    [Authorize(Roles = AppRoles.Owner)]
    [ProducesResponseType(typeof(ApiResponse<AnnouncementResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Handle(PublishAnnouncementRequest request, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(User.GetUserId(), request, cancellationToken);
        var message = result.RecipientCount == 0
            ? "The announcement was published, but the Mini-House has no current residents to notify."
            : $"The announcement was sent to {result.RecipientCount} resident(s).";
        return StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(result, message));
    }
}
