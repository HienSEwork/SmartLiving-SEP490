using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SmartLiving.Api.Common;
using SmartLiving.Api.Extensions;

namespace SmartLiving.Api.Features.Auth;

/// <summary>FE-01 Resend an OTP for email verification or password reset; never reveals whether the email exists (owner: HienNN).</summary>
[ApiController]
[Tags("Auth")]
[Route("api/v1/auth")]
[EnableRateLimiting(RateLimitPolicies.Auth)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[Produces("application/json")]
public sealed class SendOtpEndpoint(SendOtpHandler handler) : ControllerBase
{
    [HttpPost("otp/send")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<OtpSendResponse>), StatusCodes.Status202Accepted)]
    public async Task<IActionResult> Handle(SendOtpRequest request, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request, cancellationToken);
        return Accepted(ApiResponse.Ok(result, OtpMessages.Sent(request.Email, result.RetryAfterSeconds)));
    }
}
