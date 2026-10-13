using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Technicians;

/// <summary>FE-14 UC-51 View Available Technicians for the assignment picker (owner: PhucNV).</summary>
[ApiController]
[Tags("Technicians")]
[Route("api/v1/technicians")]
[Authorize]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
public sealed class ListAvailableTechniciansEndpoint(ListAvailableTechniciansHandler handler) : ControllerBase
{
    [HttpGet("available")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<TechnicianResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle([FromQuery] string? specialty, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), specialty, cancellationToken)));
}
