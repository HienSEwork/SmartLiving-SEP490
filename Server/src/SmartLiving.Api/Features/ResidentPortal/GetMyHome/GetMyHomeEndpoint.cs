using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.ResidentPortal;

/// <summary>Resident portal: my room, contract and what is still to pay.</summary>
[ApiController]
[Tags("Resident portal")]
[Route("api/v1/me/home")]
[Authorize(Roles = AppRoles.Resident)]
[Produces("application/json")]
public sealed class GetMyHomeEndpoint(GetMyHomeHandler handler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<MyHomeResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetUserId(), cancellationToken)));
}
