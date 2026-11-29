using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.MiniHouses;

/// <summary>FE-03 List Mini-Houses: an owner sees their own houses, an administrator all of them (BR-05) (owner: HienNN).</summary>
[ApiController]
[Tags("MiniHouses")]
[Route("api/v1/minihouses")]
[Produces("application/json")]
public sealed class ListMiniHousesEndpoint(ListMiniHousesHandler handler) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = AppRoles.OwnerOrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<MiniHouseResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(
        [FromQuery] Guid? ownerId,
        [FromQuery] string? city,
        [FromQuery] string? district,
        [FromQuery] string? search,
        [FromQuery] string? status,
        CancellationToken cancellationToken)
    {
        var list = await handler.HandleAsync(
            ownerId,
            city,
            district,
            search,
            status,
            User.GetUserId(),
            User.IsInRole(AppRoles.Admin),
            cancellationToken);

        return Ok(ApiResponse.Ok(list));
    }
}
