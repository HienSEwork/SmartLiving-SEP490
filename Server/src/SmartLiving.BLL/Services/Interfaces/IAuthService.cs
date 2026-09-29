using SmartLiving.BLL.DTOs.Auth;

namespace SmartLiving.BLL.Services.Interfaces;

/// <summary>FE-01 Authentication use cases UC-01 … UC-06 plus token refresh (owner: HienNN).</summary>
public interface IAuthService
{
    Task<RegisterResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);
    Task SendOtpAsync(SendOtpRequest request, CancellationToken cancellationToken);
    Task VerifyEmailAsync(VerifyEmailRequest request, CancellationToken cancellationToken);
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
    Task<LoginResponse> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken);
    Task LogoutAsync(CurrentSession session, LogoutRequest request, CancellationToken cancellationToken);
    Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken);
    Task VerifyResetOtpAsync(VerifyResetOtpRequest request, CancellationToken cancellationToken);
    Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken);
    Task<LoginResponse> ChangePasswordAsync(CurrentSession session, ChangePasswordRequest request, CancellationToken cancellationToken);
    Task<AuthUserDto> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>True when an access token id was revoked (checked by the API on every authenticated request).</summary>
    Task<bool> IsAccessTokenRevokedAsync(string tokenId, CancellationToken cancellationToken);
}
