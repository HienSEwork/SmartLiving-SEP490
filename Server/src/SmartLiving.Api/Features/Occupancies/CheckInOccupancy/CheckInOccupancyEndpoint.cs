using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Occupancies;

/// <summary>FE-06 Check-in resident to room (owner: HienNN).</summary>
[ApiController]
[Tags("Occupancies")]
[Route("api/v1/occupancies/{id:guid}/check-in")]
[Authorize(Roles = AppRoles.OwnerOrAdmin)]
[Produces("application/json")]
public sealed class CheckInOccupancyEndpoint(CheckInOccupancyHandler handler) : ControllerBase
{
    [HttpPost]
    [HttpPatch]
    [ProducesResponseType(typeof(ApiResponse<OccupancyResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Handle(
        [FromRoute] Guid id,
        [FromBody] CheckInOccupancyRequest? request,
        CancellationToken cancellationToken)
    {
        var occupancy = await handler.HandleAsync(
            id,
            request ?? new CheckInOccupancyRequest(),
            User.GetUserId(),
            User.IsInRole(AppRoles.Admin),
            cancellationToken);

        return Ok(ApiResponse.Ok(occupancy, "Nhận phòng thành công. Trạng thái lưu trú đã chuyển sang Hoạt động."));
    }
}
