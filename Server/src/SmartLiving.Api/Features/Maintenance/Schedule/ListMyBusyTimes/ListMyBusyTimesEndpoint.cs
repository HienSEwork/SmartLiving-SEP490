using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>FE-12 Busy times the signed-in technician entered that are not over yet (owner: PhucNV).</summary>
[ApiController]
[Tags("Maintenance Tasks")]
[Route("api/v1/maintenance/technicians/me/busy-times")]
[Authorize(Roles = AppRoles.Technician)]
[Produces("application/json")]
public sealed class ListMyBusyTimesEndpoint(ListMyBusyTimesHandler handler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<MyBusyTimeResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), cancellationToken)));
}
