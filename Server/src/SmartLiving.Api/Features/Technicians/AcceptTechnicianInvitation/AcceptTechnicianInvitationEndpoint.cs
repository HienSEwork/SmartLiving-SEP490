using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SmartLiving.Api.Common;
using SmartLiving.Api.Extensions;

namespace SmartLiving.Api.Features.Technicians;

/// <summary>FE-14 Public: the invited technician sets their password and gets their own login (owner: PhucNV).</summary>
[ApiController]
[Tags("Technicians")]
[Route("api/v1/technician-invitations")]
[EnableRateLimiting(RateLimitPolicies.Auth)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[Produces("application/json")]
public sealed class AcceptTechnicianInvitationEndpoint(AcceptTechnicianInvitationHandler handler) : ControllerBase
{
    [HttpPost("accept")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<AcceptTechnicianInvitationResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Handle(AcceptTechnicianInvitationRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(request, cancellationToken), "Đã tạo tài khoản kỹ thuật viên. Hãy đăng nhập."));
}
