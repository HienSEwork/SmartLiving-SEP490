using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.MiniHouses;

/// <summary>FE-03 Reactivate a Mini-House that was deactivated (owner: HienNN).</summary>
[ApiController]
[Tags("MiniHouses")]
[Route("api/v1/minihouses/{id:guid}/activate")]
[Authorize(Roles = AppRoles.OwnerOrAdmin)]
[Produces("application/json")]
public sealed class ActivateMiniHouseEndpoint(ActivateMiniHouseHandler handler) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<MiniHouseResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Handle(Guid id, CancellationToken cancellationToken)
    {
        var house = await handler.HandleAsync(id, User.GetUserId(), User.IsInRole(AppRoles.Admin), cancellationToken);
        return Ok(ApiResponse.Ok(house, "Nhà trọ đã hoạt động trở lại."));
    }
}
