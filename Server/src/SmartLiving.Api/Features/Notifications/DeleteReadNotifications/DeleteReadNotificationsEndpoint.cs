using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;

namespace SmartLiving.Api.Features.Notifications;

[ApiController]
[Tags("Notifications")]
[Route("api/v1/notifications")]
[Authorize]
[Produces("application/json")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
public sealed class DeleteReadNotificationsEndpoint(DeleteReadNotificationsHandler handler) : ControllerBase
{
    [HttpDelete("read")]
    [ProducesResponseType(typeof(ApiResponse<DeleteNotificationsResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle([FromQuery] int? olderThanDays, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(User.GetUserId(), olderThanDays, cancellationToken);
        return Ok(ApiResponse.Ok(result, $"Đã xóa {result.DeletedCount} thông báo."));
    }
}
