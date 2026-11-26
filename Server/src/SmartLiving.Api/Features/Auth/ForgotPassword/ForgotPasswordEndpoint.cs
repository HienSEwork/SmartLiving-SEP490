using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SmartLiving.Api.Common;
using SmartLiving.Api.Extensions;

namespace SmartLiving.Api.Features.Auth;

/// <summary>FE-01 UC-04 Recover Password, step 1: email a reset OTP; same answer whether or not the email exists (owner: HienNN).</summary>
[ApiController]
[Tags("Auth")]
[Route("api/v1/auth")]
[EnableRateLimiting(RateLimitPolicies.Auth)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[Produces("application/json")]
public sealed class ForgotPasswordEndpoint(ForgotPasswordHandler handler) : ControllerBase
{
    [HttpPost("password/forgot")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<OtpSendResponse>), StatusCodes.Status202Accepted)]
    public async Task<IActionResult> Handle(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request, cancellationToken);
        return Accepted(ApiResponse.Ok(result, OtpMessages.Sent(request.Email, result.RetryAfterSeconds)));
    }
}
