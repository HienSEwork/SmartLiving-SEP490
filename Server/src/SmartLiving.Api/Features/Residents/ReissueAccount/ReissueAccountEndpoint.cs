using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Api.Common;
using SmartLiving.Domain.Constants;

namespace SmartLiving.Api.Features.Residents;

/// <summary>FE-05 Issue a resident's temporary password again (owner: HienNN).</summary>
[ApiController]
[Tags("Residents")]
[Route("api/v1/residents")]
[Authorize(Roles = AppRoles.Owner)]
[Produces("application/json")]
public sealed class ReissueAccountEndpoint(ReissueAccountHandler handler) : ControllerBase
{
    [HttpPost("{id:guid}/account/temporary-password")]
    [ProducesResponseType(typeof(ApiResponse<ResidentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Handle(Guid id, ReissueAccountRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(id, request, User.GetUserId(), cancellationToken), "Đã cấp lại mật khẩu tạm."));
}
