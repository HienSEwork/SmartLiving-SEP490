using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Technicians;

/// <summary>FE-14 UC-65 Add Technician: the owner invites the technician by email (owner: PhucNV).</summary>
[ApiController]
[Tags("Technicians")]
[Route("api/v1/technicians")]
[Authorize]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
public sealed class AddTechnicianEndpoint(AddTechnicianHandler handler) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<InviteTechnicianResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Handle(CreateTechnicianRequest request, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(User.GetActor(), request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(result, InvitationMessages.Sent(result)));
    }
}
