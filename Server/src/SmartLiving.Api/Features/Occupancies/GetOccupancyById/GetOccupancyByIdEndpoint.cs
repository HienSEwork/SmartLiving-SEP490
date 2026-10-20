using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Occupancies;

/// <summary>FE-06 Get occupancy by id (owner: HienNN).</summary>
[ApiController]
[Tags("Occupancies")]
[Route("api/v1/occupancies")]
[Authorize(Roles = AppRoles.OwnerOrAdmin)]
[Produces("application/json")]
public sealed class GetOccupancyByIdEndpoint(GetOccupancyByIdHandler handler) : ControllerBase
{
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<OccupancyResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Handle(Guid id, CancellationToken cancellationToken)
    {
        var occupancy = await handler.HandleAsync(
            id,
            User.GetUserId(),
            User.IsInRole(AppRoles.Admin),
            cancellationToken);

        return Ok(ApiResponse.Ok(occupancy));
    }
}
