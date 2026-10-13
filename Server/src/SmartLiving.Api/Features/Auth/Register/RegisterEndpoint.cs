using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SmartLiving.Api.Common;
using SmartLiving.Api.Extensions;

namespace SmartLiving.Api.Features.Auth;

/// <summary>FE-01 UC-01 Register Account: creates an Unverified account and emails a 6-digit OTP (owner: HienNN).</summary>
[ApiController]
[Tags("Auth")]
[Route("api/v1/auth")]
[EnableRateLimiting(RateLimitPolicies.Auth)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
[Produces("application/json")]
public sealed class RegisterEndpoint(RegisterHandler handler) : ControllerBase
{
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<RegisterResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Handle(RegisterRequest request, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request, cancellationToken);
        var message = result.OtpSent
            ? $"An OTP has been sent to {result.Email}."
            : "Your account was created but the verification email could not be sent. Please request a new OTP.";
        return StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(result, message));
    }
}
