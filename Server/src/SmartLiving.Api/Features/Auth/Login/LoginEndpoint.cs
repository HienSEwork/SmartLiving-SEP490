using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SmartLiving.Api.Common;
using SmartLiving.Api.Extensions;

namespace SmartLiving.Api.Features.Auth;

/// <summary>
/// FE-01 UC-02 Login: returns an access token and a rotating refresh token (owner: HienNN). Browser clients
/// (<c>X-Auth-Mode: cookie</c>) receive the refresh token in an HttpOnly cookie instead of the body.
/// </summary>
[ApiController]
[Tags("Auth")]
[Route("api/v1/auth")]
[EnableRateLimiting(RateLimitPolicies.Auth)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[Produces("application/json")]
public sealed class LoginEndpoint(LoginHandler handler, RefreshTokenCookieService cookies) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(typeof(ApiResponse<LoginResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Handle(LoginRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(cookies.Deliver(HttpContext, await handler.HandleAsync(request, cancellationToken))));
}
