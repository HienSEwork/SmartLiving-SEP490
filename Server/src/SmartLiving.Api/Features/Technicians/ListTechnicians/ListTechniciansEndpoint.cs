using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Technicians;

/// <summary>FE-14 UC-66 View Technician List (owner: PhucNV).</summary>
[ApiController]
[Tags("Technicians")]
[Route("api/v1/technicians")]
[Authorize]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
[Authorize(Roles = AppRoles.OwnerOrAdmin)]
[Produces("application/json")]
public sealed class ListTechniciansEndpoint(ListTechniciansHandler handler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<TechnicianResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle([FromQuery] TechnicianQuery query, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), query, cancellationToken)));
}
