using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.MiniHouses;

/// <summary>FE-03 Delete / Deactivate Mini-House (owner: HienNN).</summary>
[ApiController]
[Tags("MiniHouses")]
[Route("api/v1/minihouses")]
[Authorize(Roles = AppRoles.OwnerOrAdmin)]
[Produces("application/json")]
public sealed class DeleteMiniHouseEndpoint(DeleteMiniHouseHandler handler) : ControllerBase
{
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Handle(Guid id, CancellationToken cancellationToken)
    {
        await handler.HandleAsync(
            id,
            User.GetUserId(),
            User.IsInRole(AppRoles.Admin),
            cancellationToken);

        return Ok(ApiResponse.Ok("Toà nhà đã được chuyển sang trạng thái ngưng hoạt động."));
    }
}
