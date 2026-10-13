using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SmartLiving.Api.Common;
using SmartLiving.Api.Extensions;

namespace SmartLiving.Api.Features.Auth;

/// <summary>FE-01 UC-04 step 3: set the new password and sign the user out everywhere (owner: HienNN).</summary>
[ApiController]
[Tags("Auth")]
[Route("api/v1/auth")]
[EnableRateLimiting(RateLimitPolicies.Auth)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[Produces("application/json")]
public sealed class ResetPasswordEndpoint(ResetPasswordHandler handler) : ControllerBase
{
    [HttpPost("password/reset")]
    [AllowAnonymous]
    public async Task<IActionResult> Handle(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        await handler.HandleAsync(request, cancellationToken);
        return Ok(ApiResponse.Ok<object?>(null, "Your password has been reset. Please log in."));
    }
}
