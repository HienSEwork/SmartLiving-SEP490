using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Technicians;

/// <summary>FE-14 Invitations the owner sent that the technician has not answered yet (owner: PhucNV).</summary>
[ApiController]
[Tags("Technicians")]
[Route("api/v1/technicians")]
[Authorize]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
public sealed class ListTechnicianInvitationsEndpoint(ListTechnicianInvitationsHandler handler) : ControllerBase
{
    [HttpGet("invitations")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<OwnerTechnicianInvitationResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), cancellationToken)));
}
