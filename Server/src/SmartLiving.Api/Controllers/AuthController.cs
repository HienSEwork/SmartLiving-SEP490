using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SmartLiving.Api.Extensions;
using SmartLiving.BLL.DTOs.Auth;
using SmartLiving.BLL.DTOs.Common;
using SmartLiving.BLL.Services.Interfaces;

namespace SmartLiving.Api.Controllers;

/// <summary>FE-01 Authentication (UC-01 … UC-06, owner: HienNN). Errors are mapped by ExceptionHandlingMiddleware.</summary>
[ApiController]
[Route("api/v1/auth")]
[EnableRateLimiting(RateLimitPolicies.Auth)]
[Produces("application/json")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
public sealed class AuthController(IAuthService authService) : ControllerBase
{
    private const string OtpAccepted = "If the email is registered, an OTP has been sent to it.";

    /// <summary>UC-01 Register Account. Creates an Unverified account and emails a 6-digit OTP.</summary>
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<RegisterResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var result = await authService.RegisterAsync(request, cancellationToken);
        var message = result.OtpSent
            ? $"An OTP has been sent to {result.Email}."
            : "Your account was created but the verification email could not be sent. Please request a new OTP.";
        return StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(result, message));
    }

    /// <summary>Resend an OTP for email verification or password reset (never reveals whether the email exists).</summary>
    [HttpPost("otp/send")]
    [AllowAnonymous]
    public async Task<IActionResult> SendOtp(SendOtpRequest request, CancellationToken cancellationToken)
    {
        await authService.SendOtpAsync(request, cancellationToken);
        return Accepted(ApiResponse.Ok<object?>(null, OtpAccepted));
    }

    /// <summary>UC-06 Verify Email.</summary>
    [HttpPost("email/verify")]
    [AllowAnonymous]
    public async Task<IActionResult> VerifyEmail(VerifyEmailRequest request, CancellationToken cancellationToken)
    {
        await authService.VerifyEmailAsync(request, cancellationToken);
        return Ok(ApiResponse.Ok<object?>(null, "Your email has been verified. You can now log in."));
    }

    /// <summary>UC-02 Login. Returns an access token and a rotating refresh token.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<LoginResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await authService.LoginAsync(request, cancellationToken)));

    /// <summary>Exchange a refresh token for a new token pair (the old refresh token is revoked).</summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<LoginResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Refresh(RefreshTokenRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await authService.RefreshAsync(request, cancellationToken)));

    /// <summary>UC-03 Logout. Revokes the refresh token and the current access token.</summary>
    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout(LogoutRequest request, CancellationToken cancellationToken)
    {
        await authService.LogoutAsync(User.GetCurrentSession(), request, cancellationToken);
        return Ok(ApiResponse.Ok<object?>(null, "You have been logged out."));
    }

    /// <summary>UC-04 Recover Password, step 1: email a reset OTP.</summary>
    [HttpPost("password/forgot")]
    [AllowAnonymous]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        await authService.ForgotPasswordAsync(request, cancellationToken);
        return Accepted(ApiResponse.Ok<object?>(null, OtpAccepted));
    }

    /// <summary>UC-04 step 2: check the reset OTP before showing the new-password form.</summary>
    [HttpPost("password/verify-otp")]
    [AllowAnonymous]
    public async Task<IActionResult> VerifyResetOtp(VerifyResetOtpRequest request, CancellationToken cancellationToken)
    {
        await authService.VerifyResetOtpAsync(request, cancellationToken);
        return Ok(ApiResponse.Ok<object?>(null, "OTP verified. Please enter a new password."));
    }

    /// <summary>UC-04 step 3: set the new password. Signs the user out everywhere.</summary>
    [HttpPost("password/reset")]
    [AllowAnonymous]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        await authService.ResetPasswordAsync(request, cancellationToken);
        return Ok(ApiResponse.Ok<object?>(null, "Your password has been reset. Please log in."));
    }

    /// <summary>UC-05 Change Password. Other sessions are signed out; this client receives a new token pair.</summary>
    [HttpPut("password/change")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<LoginResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await authService.ChangePasswordAsync(User.GetCurrentSession(), request, cancellationToken),
            "Your password has been changed."));

    /// <summary>Current authenticated user.</summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<AuthUserDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Me(CancellationToken cancellationToken) =>
        Ok(ApiResponse.Ok(await authService.GetCurrentUserAsync(User.GetUserId(), cancellationToken)));
}
