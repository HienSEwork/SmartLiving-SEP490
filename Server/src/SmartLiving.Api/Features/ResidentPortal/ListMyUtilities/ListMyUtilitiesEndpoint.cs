using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.ResidentPortal;

/// <summary>Resident portal: electricity and water readings and utility bills of my room.</summary>
[ApiController]
[Tags("Resident portal")]
[Route("api/v1/me/utilities")]
[Authorize(Roles = AppRoles.Resident)]
[Produces("application/json")]
public sealed class ListMyUtilitiesEndpoint(ListMyUtilitiesHandler handler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<MyUtilitiesResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetUserId(), cancellationToken)));
}
