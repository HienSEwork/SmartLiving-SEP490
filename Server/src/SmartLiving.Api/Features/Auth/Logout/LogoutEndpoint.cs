using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SmartLiving.Api.Common;
using SmartLiving.Api.Extensions;

namespace SmartLiving.Api.Features.Auth;

/// <summary>FE-01 UC-03 Logout: revokes the refresh token and the current access token (owner: HienNN).</summary>
[ApiController]
[Tags("Auth")]
[Route("api/v1/auth")]
[EnableRateLimiting(RateLimitPolicies.Auth)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[Produces("application/json")]
public sealed class LogoutEndpoint(LogoutHandler handler) : ControllerBase
{
    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Handle(LogoutRequest request, CancellationToken cancellationToken)
    {
        await handler.HandleAsync(User.GetCurrentSession(), request, cancellationToken);
        return Ok(ApiResponse.Ok<object?>(null, "You have been logged out."));
    }
}
