using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Maintenance;

/// <summary>
/// FE-11 UC-52/53 support (owner: PhucNV): times one of the owner's technicians is already booked, with this or any other
/// owner, so the assignment screen can lock them.
/// </summary>
[ApiController]
[Tags("Maintenance")]
[Route("api/v1/maintenance")]
[Authorize]
[Authorize(Roles = AppRoles.Owner)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
[Produces("application/json")]
public sealed class ListTechnicianBusySlotsEndpoint(ListTechnicianBusySlotsHandler handler) : ControllerBase
{
    [HttpGet("technicians/{id:guid}/busy-slots")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<TechnicianBusySlotResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(Guid id, [FromQuery] DateTimeOffset? from, [FromQuery] DateTimeOffset? to,
        CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), id, from, to, cancellationToken)));
}
