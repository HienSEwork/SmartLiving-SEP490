using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Technicians;

/// <summary>FE-14 Withdraw the pending invitation of a technician; its link stops working (owner: PhucNV).</summary>
[ApiController]
[Tags("Technicians")]
[Route("api/v1/technicians")]
[Authorize]
[Authorize(Roles = AppRoles.Owner)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
[Produces("application/json")]
public sealed class RevokeTechnicianInvitationEndpoint(RevokeTechnicianInvitationHandler handler) : ControllerBase
{
    [HttpDelete("{id:guid}/invitation")]
    [ProducesResponseType(typeof(ApiResponse<TechnicianDetailResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), id, cancellationToken), "Đã thu hồi lời mời."));
}
