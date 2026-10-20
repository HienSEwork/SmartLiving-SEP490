using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Occupancies;

/// <summary>FE-06 Designate room representative (owner: HienNN).</summary>
[ApiController]
[Tags("Occupancies")]
[Route("api/v1/occupancies/{id:guid}/representative")]
[Authorize(Roles = AppRoles.OwnerOrAdmin)]
[Produces("application/json")]
public sealed class SetRepresentativeEndpoint(SetRepresentativeHandler handler) : ControllerBase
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
        [FromBody] SetRepresentativeRequest? request,
        CancellationToken cancellationToken)
    {
        var occupancy = await handler.HandleAsync(
            id,
            request ?? new SetRepresentativeRequest(true),
            User.GetUserId(),
            User.IsInRole(AppRoles.Admin),
            cancellationToken);

        var msg = (request?.IsRepresentative ?? true)
            ? "Đã chỉ định cư dân làm đại diện phòng thành công."
            : "Đã hủy quyền đại diện phòng của cư dân.";
        return Ok(ApiResponse.Ok(occupancy, msg));
    }
}
