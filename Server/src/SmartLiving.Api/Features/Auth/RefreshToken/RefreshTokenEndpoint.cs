using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SmartLiving.Api.Common;
using SmartLiving.Api.Extensions;
using SmartLiving.Domain.Exceptions;

namespace SmartLiving.Api.Features.Auth;

/// <summary>
/// FE-01 Exchange a refresh token for a new token pair; the old refresh token is revoked (owner: HienNN).
/// Browser clients send no body: the token is read from, and the new one written to, the HttpOnly cookie.
/// </summary>
[ApiController]
[Tags("Auth")]
[Route("api/v1/auth")]
[EnableRateLimiting(RateLimitPolicies.AuthSession)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[Produces("application/json")]
public sealed class RefreshTokenEndpoint(RefreshTokenHandler handler, RefreshTokenCookieService cookies) : ControllerBase
{
    [HttpPost("refresh")]
    [AllowAnonymous]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(typeof(ApiResponse<LoginResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Handle([FromBody] RefreshTokenRequest? request, CancellationToken cancellationToken)
    {
        try
        {
            var session = await handler.HandleAsync(cookies.Read(Request, request?.RefreshToken), cancellationToken);
            return Ok(ApiResponse.Ok(cookies.Deliver(HttpContext, session)));
        }
        catch (BusinessException)
        {
            cookies.Clear(HttpContext);     // a refused cookie is useless: drop it so the client goes to the login page
            throw;
        }
    }
}
