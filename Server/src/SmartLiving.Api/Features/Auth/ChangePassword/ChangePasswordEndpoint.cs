using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SmartLiving.Api.Common;
using SmartLiving.Api.Extensions;

namespace SmartLiving.Api.Features.Auth;

/// <summary>FE-01 UC-05 Change Password: other sessions are signed out, this client receives a new token pair (owner: HienNN).</summary>
[ApiController]
[Tags("Auth")]
[Route("api/v1/auth")]
[EnableRateLimiting(RateLimitPolicies.Auth)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[Produces("application/json")]
public sealed class ChangePasswordEndpoint(ChangePasswordHandler handler, RefreshTokenCookieService cookies) : ControllerBase
{
    [HttpPut("password/change")]
    [Authorize]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(typeof(ApiResponse<LoginResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Handle(ChangePasswordRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(cookies.Deliver(HttpContext, await handler.HandleAsync(User.GetCurrentSession(), request, cancellationToken)),
            "Đổi mật khẩu thành công."));
}
