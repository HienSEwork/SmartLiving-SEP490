using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Technicians;

/// <summary>FE-14 Invitations from owners waiting for the signed-in technician (owner: PhucNV).</summary>
[ApiController]
[Tags("Technicians")]
[Route("api/v1/technician-invitations")]
[Authorize]
[Authorize(Roles = AppRoles.Technician)]
[Produces("application/json")]
public sealed class ListMyTechnicianInvitationsEndpoint(ListMyTechnicianInvitationsHandler handler) : ControllerBase
{
    [HttpGet("mine")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<MyTechnicianInvitationResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), cancellationToken)));
}
