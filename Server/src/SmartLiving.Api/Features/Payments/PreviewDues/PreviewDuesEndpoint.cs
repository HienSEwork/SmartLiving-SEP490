using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Payments;

/// <summary>
/// FE-23 UC-23.1 preview (owner: AnNCH): what generating the dues of a period would do for each contract, before
/// anything is saved.
/// </summary>
[ApiController]
[Tags("Payments")]
[Route("api/v1/dues")]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
public sealed class PreviewDuesEndpoint(PreviewDuesHandler handler) : ControllerBase
{
    [HttpGet("preview")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<DuePreviewResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle([FromQuery] string? period, [FromQuery] Guid? miniHouseId, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), period, miniHouseId, cancellationToken)));
}
