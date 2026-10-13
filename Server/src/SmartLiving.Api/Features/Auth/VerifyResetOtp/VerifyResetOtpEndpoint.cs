using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SmartLiving.Api.Common;
using SmartLiving.Api.Extensions;

namespace SmartLiving.Api.Features.Auth;

/// <summary>FE-01 UC-04 step 2: check the reset OTP before showing the new-password form (owner: HienNN).</summary>
[ApiController]
[Tags("Auth")]
[Route("api/v1/auth")]
[EnableRateLimiting(RateLimitPolicies.Auth)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[Produces("application/json")]
public sealed class VerifyResetOtpEndpoint(VerifyResetOtpHandler handler) : ControllerBase
{
    [HttpPost("password/verify-otp")]
    [AllowAnonymous]
    public async Task<IActionResult> Handle(VerifyResetOtpRequest request, CancellationToken cancellationToken)
    {
        await handler.HandleAsync(request, cancellationToken);
        return Ok(ApiResponse.Ok<object?>(null, "OTP verified. Please enter a new password."));
    }
}
