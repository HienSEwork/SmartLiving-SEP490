using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Technicians;

/// <summary>FE-14 UC-68 Update Technician Availability of the signed-in technician (owner: PhucNV).</summary>
[ApiController]
[Tags("Technicians")]
[Route("api/v1/technicians")]
[Authorize]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
[Authorize(Roles = AppRoles.Technician)]
[Produces("application/json")]
public sealed class UpdateMyAvailabilityEndpoint(UpdateMyAvailabilityHandler handler) : ControllerBase
{
    [HttpPut("me/availability")]
    [ProducesResponseType(typeof(ApiResponse<TechnicianResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(UpdateAvailabilityRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), request, cancellationToken),
            "Your availability has been updated."));
}
