using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.MiniHouses;

/// <summary>FE-03 Create Mini-House (owner: HienNN).</summary>
[ApiController]
[Tags("MiniHouses")]
[Route("api/v1/minihouses")]
[Authorize(Roles = AppRoles.OwnerOrAdmin)]
[Produces("application/json")]
public sealed class CreateMiniHouseEndpoint(CreateMiniHouseHandler handler) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<MiniHouseResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Handle(CreateMiniHouseRequest request, CancellationToken cancellationToken)
    {
        var house = await handler.HandleAsync(request, User.GetUserId(), cancellationToken);
        return CreatedAtAction(
            nameof(GetMiniHouseByIdEndpoint.Handle),
            nameof(GetMiniHouseByIdEndpoint),
            new { id = house.Id },
            ApiResponse.Ok(house));
    }
}
