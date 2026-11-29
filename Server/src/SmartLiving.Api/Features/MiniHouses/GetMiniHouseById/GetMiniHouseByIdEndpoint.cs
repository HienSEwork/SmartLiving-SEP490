using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.MiniHouses;

/// <summary>FE-03 Get Mini-House by id: the managing owner or an administrator (BR-05) (owner: HienNN).</summary>
[ApiController]
[Tags("MiniHouses")]
[Route("api/v1/minihouses")]
[Produces("application/json")]
public sealed class GetMiniHouseByIdEndpoint(GetMiniHouseByIdHandler handler) : ControllerBase
{
    [HttpGet("{id:guid}")]
    [Authorize(Roles = AppRoles.OwnerOrAdmin)]
    [ProducesResponseType(typeof(ApiResponse<MiniHouseResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Handle(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(id, User.GetUserId(), User.IsInRole(AppRoles.Admin), cancellationToken)));
}
