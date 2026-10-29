using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Occupancies;

/// <summary>FE-06 List occupancies (owner: HienNN).</summary>
[ApiController]
[Tags("Occupancies")]
[Route("api/v1/occupancies")]
[Authorize(Roles = AppRoles.OwnerOrAdmin)]
[Produces("application/json")]
public sealed class ListOccupanciesEndpoint(ListOccupanciesHandler handler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<OccupancyResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Handle(
        [FromQuery] ListOccupanciesQuery query,
        CancellationToken cancellationToken)
    {
        var occupancies = await handler.HandleAsync(
            query,
            User.GetUserId(),
            User.IsInRole(AppRoles.Admin),
            cancellationToken);

        return Ok(ApiResponse.Ok(occupancies));
    }
}
