using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Technicians;

/// <summary>FE-14 Invite a technician to create their own login (sending again replaces the earlier link) (owner: PhucNV).</summary>
[ApiController]
[Tags("Technicians")]
[Route("api/v1/technicians")]
[Authorize]
[Authorize(Roles = AppRoles.Owner)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
[Produces("application/json")]
public sealed class InviteTechnicianEndpoint(InviteTechnicianHandler handler) : ControllerBase
{
    [HttpPost("{id:guid}/invitation")]
    [ProducesResponseType(typeof(ApiResponse<InviteTechnicianResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Handle(Guid id, InviteTechnicianRequest request, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(User.GetActor(), id, request, cancellationToken);
        var message = result.Linked
            ? "Email đã có tài khoản kỹ thuật viên nên được liên kết ngay."
            : result.EmailSent
                ? "Đã gửi lời mời tạo tài khoản."
                : "Đã tạo lời mời nhưng chưa gửi được email. Hãy gửi lại.";
        return Ok(ApiResponse.Ok(result, message));
    }
}
