using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using AutoMapper;
using SmartLiving.BLL.DTOs.Auth;
using SmartLiving.BLL.Exceptions;
using SmartLiving.BLL.Integrations.Email;
using SmartLiving.BLL.Options;
using SmartLiving.BLL.Security;
using SmartLiving.BLL.Services.Interfaces;
using SmartLiving.DAL.Models;
using SmartLiving.DAL.Repositories.Interfaces;

namespace SmartLiving.BLL.Services.Implementations;

/// <summary>FE-01 Authentication use cases UC-01 … UC-06 plus token refresh.</summary>
public sealed class AuthService(
    IUserRepository userRepository,
    IAuthOtpRepository otpRepository,
    IRefreshTokenRepository refreshTokenRepository,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    ITokenRevocationStore revocationStore,
    IEmailSender emailSender,
    IMapper mapper,
    TimeProvider clock,
    AuthOptions options) : IAuthService
{
    // Messages from Report 3 §5.3.
    private static string Msg02(string label) => $"The {label} field is required.";
    private const string Msg03 = "Invalid input. Please check again.";
    private const string Msg04 = "This record already exists.";
    private const string Msg07 = "Incorrect email or password.";
    private const string Msg09 = "Invalid or expired OTP.";
    private const string PasswordPolicy = "Password must be at least 8 characters and contain both letters and numbers.";

    // Verified against when the email is unknown so both login failures take the same time.
    private readonly Lazy<string> _dummyHash = new(() => passwordHasher.Hash("timing-equaliser-0"));

    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    // ---------------------------------------------------------------- UC-01 Register
    public async Task<RegisterResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var fullName = Required(request.FullName, "fullName", "full name");
        if (fullName.Length > 150)
        {
            throw Invalid("fullName");
        }
        var email = ValidEmail(request.Email);
        var phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
        if (phone is not null && !IsValidPhone(phone))
        {
            throw Invalid("phone");
        }
        ValidateNewPassword(request.Password, request.ConfirmPassword, "password");
        var role = string.IsNullOrWhiteSpace(request.Role) ? UserRoles.Resident : request.Role.Trim().ToUpperInvariant();
        if (!UserRoles.SelfRegistrable.Contains(role))
        {
            throw Invalid("role");
        }

        var now = Now;
        var existing = await userRepository.GetByEmailAsync(email, cancellationToken);
        if (existing is { Status: not UserStatus.Unverified })   // BR-01
        {
            throw new BusinessException(ErrorKind.Conflict, "MSG04", Msg04, "email");
        }

        var passwordHash = passwordHasher.Hash(request.Password);
        if (existing is not null)
        {
            // An abandoned sign-up: whoever proves they own the mailbox with the OTP takes the account over,
            // so the details can be replaced safely and the user is not stuck on "already exists".
            existing.ReplaceUnverifiedRegistration(fullName, phone, role, passwordHash, now);
            var latest = await otpRepository.GetLatestAsync(existing.Id, OtpPurpose.EmailVerification, cancellationToken);
            if (latest is not null && now - latest.CreatedAt < options.OtpResendCooldown)
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return new RegisterResponse(existing.Id, existing.Email, existing.Status, true);   // the previous code is still valid
            }
            return await IssueRegistrationOtpAsync(existing, now, cancellationToken);
        }

        var user = new User(Guid.NewGuid(), email, fullName, phone, role, passwordHash, UserStatus.Unverified, now);
        await userRepository.AddAsync(user, cancellationToken);
        return await IssueRegistrationOtpAsync(user, now, cancellationToken);
    }

    // ---------------------------------------------------------------- resend OTP (UC-04, UC-06)
    public async Task SendOtpAsync(SendOtpRequest request, CancellationToken cancellationToken)
    {
        var email = ValidEmail(request.Email);
        var purpose = request.Purpose?.Trim().ToUpperInvariant();
        if (!OtpPurpose.IsValid(purpose))
        {
            throw Invalid("purpose");
        }

        // BR-06: the response never reveals whether the email exists, so every branch returns silently.
        var user = await userRepository.GetByEmailAsync(email, cancellationToken);
        if (user is null
            || (purpose == OtpPurpose.EmailVerification && user.Status != UserStatus.Unverified)
            || (purpose == OtpPurpose.PasswordReset && !user.IsActive))
        {
            return;
        }
        await IssueAndSendIfCooledDownAsync(user, purpose!, cancellationToken);
    }

    // ---------------------------------------------------------------- UC-06 Verify Email
    public async Task VerifyEmailAsync(VerifyEmailRequest request, CancellationToken cancellationToken)
    {
        var email = ValidEmail(request.Email);
        var user = await userRepository.GetByEmailAsync(email, cancellationToken)
                   ?? throw OtpFailed();
        var otp = await CheckOtpAsync(user, OtpPurpose.EmailVerification, request.Code, cancellationToken);

        var now = Now;
        otp.Consume(now);
        user.MarkEmailVerified(now);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    // ---------------------------------------------------------------- UC-02 Login
    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var email = Required(request.Email, "email", "email");
        var password = request.Password ?? string.Empty;
        if (password.Length == 0)
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", Msg02("password"), "password");
        }

        var user = await userRepository.GetByEmailAsync(User.NormalizeEmail(email), cancellationToken);
        if (user is null)
        {
            passwordHasher.Verify(password, _dummyHash.Value);
            throw new BusinessException(ErrorKind.Unauthorized, "MSG07", Msg07);
        }
        var now = Now;
        if (user.IsTemporarilyLocked(now))
        {
            // Not even the password is checked, so guessing cannot continue during the lockout.
            throw TemporarilyLocked(user, now);
        }
        if (!passwordHasher.Verify(password, user.PasswordHash))
        {
            user.RegisterFailedLogin(now, options.MaxFailedLoginAttempts, options.LoginLockoutDuration);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            throw new BusinessException(ErrorKind.Unauthorized, "MSG07", Msg07);
        }
        EnsureCanSignIn(user);
        user.RecordLogin(now);
        return await IssueSessionAsync(user, cancellationToken);
    }

    // ---------------------------------------------------------------- token refresh (rotation + reuse detection)
    public async Task<LoginResponse> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            throw InvalidRefreshToken();
        }
        var now = Now;
        var stored = await refreshTokenRepository.GetByTokenHashAsync(Sha256(request.RefreshToken), cancellationToken)
                     ?? throw InvalidRefreshToken();

        if (!stored.IsActive(now))
        {
            if (stored.ReplacedByTokenId is not null)
            {
                // A rotated token was presented again: treat as theft and end every session of the user.
                await RevokeAllRefreshTokensAsync(stored.UserId, now, cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            throw InvalidRefreshToken();
        }

        var user = await userRepository.GetByIdAsync(stored.UserId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            stored.Revoke(now);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            throw InvalidRefreshToken();
        }

        var (raw, next) = NewRefreshToken(user.Id, now);
        stored.Revoke(now, next.Id);
        await refreshTokenRepository.AddAsync(next, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Session(user, raw, next);
    }

    // ---------------------------------------------------------------- UC-03 Logout
    public async Task LogoutAsync(CurrentSession session, LogoutRequest request, CancellationToken cancellationToken)
    {
        var now = Now;
        if (!string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            var stored = await refreshTokenRepository.GetByTokenHashAsync(Sha256(request.RefreshToken), cancellationToken);
            if (stored is not null && stored.UserId == session.UserId)
            {
                stored.Revoke(now);
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
        }
        await RevokeAccessTokenAsync(session, cancellationToken);
    }

    // ---------------------------------------------------------------- UC-04 Recover Password
    public async Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        var email = ValidEmail(request.Email);
        var user = await userRepository.GetByEmailAsync(email, cancellationToken);
        if (user is null || !user.IsActive)
        {
            return;     // BR-06: same response whether or not the account exists
        }
        await IssueAndSendIfCooledDownAsync(user, OtpPurpose.PasswordReset, cancellationToken);
    }

    public async Task VerifyResetOtpAsync(VerifyResetOtpRequest request, CancellationToken cancellationToken)
    {
        var email = ValidEmail(request.Email);
        var user = await userRepository.GetByEmailAsync(email, cancellationToken) ?? throw OtpFailed();
        // Checked but not consumed: the same code authorises the reset on the next screen.
        await CheckOtpAsync(user, OtpPurpose.PasswordReset, request.Code, cancellationToken);
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        var email = ValidEmail(request.Email);
        ValidateNewPassword(request.NewPassword, request.ConfirmPassword, "newPassword");
        var user = await userRepository.GetByEmailAsync(email, cancellationToken) ?? throw OtpFailed();
        var otp = await CheckOtpAsync(user, OtpPurpose.PasswordReset, request.Code, cancellationToken);

        var now = Now;
        otp.Consume(now);
        user.ChangePasswordHash(passwordHasher.Hash(request.NewPassword), now);
        user.ResetFailedLogins();
        await RevokeAllRefreshTokensAsync(user.Id, now, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    // ---------------------------------------------------------------- UC-05 Change Password
    public async Task<LoginResponse> ChangePasswordAsync(CurrentSession session, ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(session.UserId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            throw new BusinessException(ErrorKind.Unauthorized, "UNAUTHORIZED", "Your session is no longer valid. Please log in again.");
        }
        if (string.IsNullOrEmpty(request.CurrentPassword))
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", Msg02("current password"), "currentPassword");
        }
        if (!passwordHasher.Verify(request.CurrentPassword, user.PasswordHash))
        {
            throw new BusinessException(ErrorKind.Validation, "INVALID_CURRENT_PASSWORD", "The current password is incorrect.", "currentPassword");
        }
        ValidateNewPassword(request.NewPassword, request.ConfirmPassword, "newPassword");
        if (request.NewPassword == request.CurrentPassword)
        {
            throw new BusinessException(ErrorKind.Validation, "PASSWORD_UNCHANGED",
                "The new password must be different from the current password.", "newPassword");
        }

        var now = Now;
        user.ChangePasswordHash(passwordHasher.Hash(request.NewPassword), now);
        // Every other device must sign in again; this device receives a fresh session.
        await RevokeAllRefreshTokensAsync(user.Id, now, cancellationToken);
        await RevokeAccessTokenAsync(session, cancellationToken);
        return await IssueSessionAsync(user, cancellationToken);
    }

    public async Task<AuthUserDto> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            throw new BusinessException(ErrorKind.Unauthorized, "UNAUTHORIZED", "Your session is no longer valid. Please log in again.");
        }
        return ToDto(user);
    }

    public Task<bool> IsAccessTokenRevokedAsync(string tokenId, CancellationToken cancellationToken) =>
        revocationStore.IsRevokedAsync(tokenId, cancellationToken);

    // ---------------------------------------------------------------- helpers
    private static void EnsureCanSignIn(User user)
    {
        switch (user.Status)
        {
            case UserStatus.Active:
                return;
            case UserStatus.Unverified:     // UC-02 A3: client redirects to Verify Email
                throw new BusinessException(ErrorKind.Forbidden, "EMAIL_NOT_VERIFIED",
                    "Your email has not been verified. Please enter the OTP sent to your email.");
            default:                        // UC-02 A2
                throw new BusinessException(ErrorKind.Forbidden, "ACCOUNT_LOCKED",
                    "Your account is locked. Please contact the administrator.");
        }
    }

    private static BusinessException TemporarilyLocked(User user, DateTime now)
    {
        var minutes = Math.Max(1, (int)Math.Ceiling((user.LockoutEndsAt!.Value - now).TotalMinutes));
        return new BusinessException(ErrorKind.Forbidden, "ACCOUNT_TEMPORARILY_LOCKED",
            $"Too many failed attempts. Please try again in {minutes} minute(s) or reset your password.");
    }

    private async Task<LoginResponse> IssueSessionAsync(User user, CancellationToken cancellationToken)
    {
        var (raw, token) = NewRefreshToken(user.Id, Now);
        await refreshTokenRepository.AddAsync(token, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Session(user, raw, token);
    }

    private LoginResponse Session(User user, string rawRefreshToken, RefreshToken refreshToken)
    {
        var access = tokenService.CreateAccessToken(user);
        return new LoginResponse(access.Token, access.ExpiresAt, rawRefreshToken, refreshToken.ExpiresAt, ToDto(user));
    }

    private (string Raw, RefreshToken Token) NewRefreshToken(Guid userId, DateTime now)
    {
        var raw = Base64Url(RandomNumberGenerator.GetBytes(48));
        return (raw, new RefreshToken(Guid.NewGuid(), userId, Sha256(raw), now, options.RefreshTokenLifetime));
    }

    private async Task RevokeAllRefreshTokensAsync(Guid userId, DateTime now, CancellationToken cancellationToken)
    {
        foreach (var token in await refreshTokenRepository.ListActiveAsync(userId, now, cancellationToken))
        {
            token.Revoke(now);
        }
    }

    private async Task RevokeAccessTokenAsync(CurrentSession session, CancellationToken cancellationToken)
    {
        if (session.TokenId is not null && session.TokenExpiresAt is not null)
        {
            await revocationStore.RevokeAsync(session.TokenId, session.TokenExpiresAt.Value, cancellationToken);
        }
    }

    private async Task<RegisterResponse> IssueRegistrationOtpAsync(User user, DateTime now, CancellationToken cancellationToken)
    {
        var code = await IssueOtpAsync(user, OtpPurpose.EmailVerification, now, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        var sent = await TrySendOtpAsync(user.Email, code, OtpPurpose.EmailVerification, cancellationToken);
        return new RegisterResponse(user.Id, user.Email, user.Status, sent);
    }

    private async Task IssueAndSendIfCooledDownAsync(User user, string purpose, CancellationToken cancellationToken)
    {
        var now = Now;
        var latest = await otpRepository.GetLatestAsync(user.Id, purpose, cancellationToken);
        if (latest is not null && now - latest.CreatedAt < options.OtpResendCooldown)
        {
            return;
        }
        var code = await IssueOtpAsync(user, purpose, now, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await TrySendOtpAsync(user.Email, code, purpose, cancellationToken);
    }

    private async Task<string> IssueOtpAsync(User user, string purpose, DateTime now, CancellationToken cancellationToken)
    {
        // A new code supersedes every open code of the same purpose.
        foreach (var open in await otpRepository.ListOpenAsync(user.Id, purpose, cancellationToken))
        {
            open.Consume(now);
        }
        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6", null);
        await otpRepository.AddAsync(
            new AuthOtp(Guid.NewGuid(), user.Id, purpose, OtpHash(user.Id, purpose, code), now, options.OtpLifetime),
            cancellationToken);
        return code;
    }

    private async Task<AuthOtp> CheckOtpAsync(User user, string purpose, string? code, CancellationToken cancellationToken)
    {
        var otp = await otpRepository.GetLatestAsync(user.Id, purpose, cancellationToken);
        if (otp is null || !otp.IsUsable(Now))
        {
            throw OtpFailed();
        }
        var candidate = (code ?? string.Empty).Trim();
        var expected = Encoding.UTF8.GetBytes(otp.CodeHash);
        var actual = Encoding.UTF8.GetBytes(OtpHash(user.Id, purpose, candidate));
        if (candidate.Length != 6 || !CryptographicOperations.FixedTimeEquals(expected, actual))
        {
            otp.RegisterFailedAttempt();
            await unitOfWork.SaveChangesAsync(cancellationToken);
            throw OtpFailed();
        }
        return otp;
    }

    private async Task<bool> TrySendOtpAsync(string email, string code, string purpose, CancellationToken cancellationToken)
    {
        try
        {
            await emailSender.SendOtpAsync(email, code, purpose, cancellationToken);
            return true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // UC-01/UC-04 exception flow: the account stays created; the user is told to retry sending.
            return false;
        }
    }

    private static string OtpHash(Guid userId, string purpose, string code) => Sha256($"{userId:N}:{purpose}:{code}");

    private static string Sha256(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private AuthUserDto ToDto(User user) => mapper.Map<AuthUserDto>(user);

    private static string Required(string? value, string field, string label)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", Msg02(label), field);
        }
        return value.Trim();
    }

    private static string ValidEmail(string? value)
    {
        var email = User.NormalizeEmail(Required(value, "email", "email"));
        if (email.Length > 254 || !MailAddress.TryCreate(email, out var parsed) || parsed.Address != email || !email.Contains('.', StringComparison.Ordinal))
        {
            throw Invalid("email");
        }
        return email;
    }

    private static bool IsValidPhone(string phone) =>
        phone.Length is >= 8 and <= 15 && phone.Select((c, i) => char.IsDigit(c) || (i == 0 && c == '+')).All(ok => ok);

    /// <summary>BR-03: at least 8 characters with both letters and numbers.</summary>
    private static void ValidateNewPassword(string? password, string? confirmation, string field)
    {
        if (string.IsNullOrEmpty(password))
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", Msg02("password"), field);
        }
        if (password.Length is < 8 or > 128 || !password.Any(char.IsLetter) || !password.Any(char.IsDigit))
        {
            throw new BusinessException(ErrorKind.Validation, "PASSWORD_POLICY", PasswordPolicy, field);
        }
        if (password != confirmation)
        {
            throw new BusinessException(ErrorKind.Validation, "PASSWORD_MISMATCH", "Password confirmation does not match.", "confirmPassword");
        }
    }

    private static BusinessException Invalid(string field) => new(ErrorKind.Validation, "MSG03", Msg03, field);

    private static BusinessException OtpFailed() => new(ErrorKind.Validation, "MSG09", Msg09, "code");

    private static BusinessException InvalidRefreshToken() =>
        new(ErrorKind.Unauthorized, "INVALID_REFRESH_TOKEN", "Your session has expired. Please log in again.");
}
