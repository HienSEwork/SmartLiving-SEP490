using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SmartLiving.Api.Common;
using SmartLiving.Api.Extensions;

namespace SmartLiving.Api.Features.Auth;

/// <summary>FE-01 UC-06 Verify Email (owner: HienNN).</summary>
[ApiController]
[Tags("Auth")]
[Route("api/v1/auth")]
[EnableRateLimiting(RateLimitPolicies.Auth)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[Produces("application/json")]
public sealed class VerifyEmailEndpoint(VerifyEmailHandler handler) : ControllerBase
{
    [HttpPost("email/verify")]
    [AllowAnonymous]
    public async Task<IActionResult> Handle(VerifyEmailRequest request, CancellationToken cancellationToken)
    {
        await handler.HandleAsync(request, cancellationToken);
        return Ok(ApiResponse.Ok<object?>(null, "Your email has been verified. You can now log in."));
    }
}
