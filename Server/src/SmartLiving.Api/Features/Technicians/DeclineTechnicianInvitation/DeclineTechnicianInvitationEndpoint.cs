using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Technicians;

/// <summary>FE-14 The signed-in technician declines an owner's invitation (owner: PhucNV).</summary>
[ApiController]
[Tags("Technicians")]
[Route("api/v1/technician-invitations")]
[Authorize]
[Authorize(Roles = AppRoles.Technician)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[Produces("application/json")]
public sealed class DeclineTechnicianInvitationEndpoint(DeclineTechnicianInvitationHandler handler) : ControllerBase
{
    [HttpPost("{id:guid}/decline")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(Guid id, CancellationToken cancellationToken)
    {
        await handler.HandleAsync(User.GetActor(), id, cancellationToken);
        return Ok(ApiResponse.Ok<object?>(null, "Đã từ chối lời mời."));
    }
}
