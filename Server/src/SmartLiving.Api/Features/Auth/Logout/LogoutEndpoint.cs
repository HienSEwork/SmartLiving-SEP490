using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SmartLiving.Api.Common;
using SmartLiving.Api.Extensions;

namespace SmartLiving.Api.Features.Auth;

/// <summary>
/// FE-01 UC-03 Logout: revokes the refresh token and the current access token (owner: HienNN).
/// It also works once the access token has expired: holding the refresh token (body or HttpOnly cookie) is enough to
/// revoke it, so an idle browser can always end its session and drop its cookie.
/// </summary>
[ApiController]
[Tags("Auth")]
[Route("api/v1/auth")]
[EnableRateLimiting(RateLimitPolicies.AuthSession)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[Produces("application/json")]
public sealed class LogoutEndpoint(LogoutHandler handler, RefreshTokenCookieService cookies) : ControllerBase
{
    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle([FromBody] LogoutRequest? request, CancellationToken cancellationToken)
    {
        var session = User.Identity?.IsAuthenticated == true ? User.GetCurrentSession() : null;
        await handler.HandleAsync(session, cookies.Read(Request, request?.RefreshToken), cancellationToken);
        cookies.Clear(HttpContext);
        return Ok(ApiResponse.Ok<object?>(null, "Bạn đã đăng xuất."));
    }
}
