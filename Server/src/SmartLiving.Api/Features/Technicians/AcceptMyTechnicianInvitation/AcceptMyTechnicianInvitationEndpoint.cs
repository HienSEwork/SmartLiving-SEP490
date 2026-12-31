using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Technicians;

/// <summary>FE-14 The signed-in technician accepts an owner's invitation and joins that owner's team (owner: PhucNV).</summary>
[ApiController]
[Tags("Technicians")]
[Route("api/v1/technician-invitations")]
[Authorize]
[Authorize(Roles = AppRoles.Technician)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[Produces("application/json")]
public sealed class AcceptMyTechnicianInvitationEndpoint(AcceptMyTechnicianInvitationHandler handler) : ControllerBase
{
    [HttpPost("{id:guid}/accept")]
    [ProducesResponseType(typeof(ApiResponse<AcceptMyTechnicianInvitationResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Handle(Guid id, AcceptMyTechnicianInvitationRequest? request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(User.GetActor(), id, request, cancellationToken),
            "Đã tham gia đội kỹ thuật. Bạn có thể nhận việc từ chủ nhà này."));
}
