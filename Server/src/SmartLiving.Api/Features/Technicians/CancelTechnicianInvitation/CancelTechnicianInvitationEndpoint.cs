using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Technicians;

/// <summary>FE-14 Withdraw an invitation sent to a new technician; its link stops working (owner: PhucNV).</summary>
[ApiController]
[Tags("Technicians")]
[Route("api/v1/technicians")]
[Authorize]
[Authorize(Roles = AppRoles.Owner)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
[Produces("application/json")]
public sealed class CancelTechnicianInvitationEndpoint(CancelTechnicianInvitationHandler handler) : ControllerBase
{
    [HttpDelete("invitations/{invitationId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(Guid invitationId, CancellationToken cancellationToken)
    {
        await handler.HandleAsync(User.GetActor(), invitationId, cancellationToken);
        return Ok(ApiResponse.Ok<object?>(null, "Đã thu hồi lời mời."));
    }
}
