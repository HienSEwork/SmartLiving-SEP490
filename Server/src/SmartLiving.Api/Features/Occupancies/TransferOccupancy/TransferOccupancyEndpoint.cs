using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Occupancies;

/// <summary>FE-06 Transfer resident between rooms (owner: HienNN).</summary>
[ApiController]
[Tags("Occupancies")]
[Route("api/v1/occupancies/{id:guid}/transfer")]
[Authorize(Roles = AppRoles.OwnerOrAdmin)]
[Produces("application/json")]
public sealed class TransferOccupancyEndpoint(TransferOccupancyHandler handler) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<OccupancyResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Handle(
        [FromRoute] Guid id,
        [FromBody] TransferOccupancyRequest request,
        CancellationToken cancellationToken)
    {
        var occupancy = await handler.HandleAsync(
            id,
            request,
            User.GetUserId(),
            User.IsInRole(AppRoles.Admin),
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(occupancy, "Chuyển phòng cho cư dân thành công."));
    }
}
