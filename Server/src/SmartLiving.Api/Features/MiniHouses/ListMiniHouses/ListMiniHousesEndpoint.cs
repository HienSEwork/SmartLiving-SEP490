using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.MiniHouses;

/// <summary>FE-03 List Mini-Houses: public listing and owner-filtered listing (owner: HienNN).</summary>
[ApiController]
[Tags("MiniHouses")]
[Route("api/v1/minihouses")]
[Produces("application/json")]
public sealed class ListMiniHousesEndpoint(ListMiniHousesHandler handler) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<MiniHouseResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(
        [FromQuery] Guid? ownerId,
        [FromQuery] string? city,
        [FromQuery] string? district,
        [FromQuery] string? search,
        [FromQuery] string? status,
        [FromQuery] bool? myHouses,
        CancellationToken cancellationToken)
    {
        var actorId = User.Identity?.IsAuthenticated == true ? User.GetUserId() : Guid.Empty;
        var isAdmin = User.Identity?.IsAuthenticated == true && User.IsInRole(AppRoles.Admin);
        var isOwner = User.Identity?.IsAuthenticated == true && User.IsInRole(AppRoles.Owner);

        var list = await handler.HandleAsync(
            ownerId,
            city,
            district,
            search,
            status,
            myHouses == true || isOwner,
            actorId,
            isAdmin,
            cancellationToken);

        return Ok(ApiResponse.Ok(list));
    }
}
