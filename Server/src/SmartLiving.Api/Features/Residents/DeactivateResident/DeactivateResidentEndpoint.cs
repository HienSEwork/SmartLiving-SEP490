using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Residents;

/// <summary>FE-05 Remove (deactivate) resident (owner: LocTT, done by HienNN).</summary>
[ApiController]
[Tags("Residents")]
[Route("api/v1/residents")]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
public sealed class DeactivateResidentEndpoint(DeactivateResidentHandler handler) : ControllerBase
{
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<ResidentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Handle(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(id, User.GetUserId(), cancellationToken), "Cư dân đã chuyển sang ngưng hoạt động."));
}
