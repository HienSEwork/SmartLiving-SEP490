using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;

namespace SmartLiving.Api.Features.Notifications;

[ApiController]
[Tags("Notifications")]
[Route("api/v1/notifications")]
[Authorize]
[Produces("application/json")]
public sealed class DeleteNotificationEndpoint(DeleteNotificationHandler handler) : ControllerBase
{
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Handle(Guid id, CancellationToken cancellationToken)
    {
        await handler.HandleAsync(User.GetUserId(), id, cancellationToken);
        return Ok(ApiResponse.Ok<object?>(null, "Đã xóa thông báo."));
    }
}
