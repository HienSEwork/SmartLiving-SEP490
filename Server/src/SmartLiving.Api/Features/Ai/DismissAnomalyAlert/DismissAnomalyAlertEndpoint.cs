using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Ai;

[ApiController]
[Tags("Ai")]
[Route("api/v1/ai/anomalies")]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
public sealed class DismissAnomalyAlertEndpoint(DismissAnomalyAlertHandler handler) : ControllerBase
{
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Handle(Guid id, CancellationToken cancellationToken)
    {
        await handler.HandleAsync(User.GetActor(), id, cancellationToken);
        return Ok(ApiResponse.Ok<object?>(null, "Đã xoá cảnh báo."));
    }
}
