using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SmartLiving.Api.Common;
using SmartLiving.Api.Extensions;

namespace SmartLiving.Api.Features.Technicians;

/// <summary>FE-14 Public: check an invitation link before setting the password (rate limited like sign-in) (owner: PhucNV).</summary>
[ApiController]
[Tags("Technicians")]
[Route("api/v1/technician-invitations")]
[EnableRateLimiting(RateLimitPolicies.Auth)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[Produces("application/json")]
public sealed class PreviewTechnicianInvitationEndpoint(PreviewTechnicianInvitationHandler handler) : ControllerBase
{
    [HttpPost("preview")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<TechnicianInvitationPreviewResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(PreviewTechnicianInvitationRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await handler.HandleAsync(request, cancellationToken)));
}
