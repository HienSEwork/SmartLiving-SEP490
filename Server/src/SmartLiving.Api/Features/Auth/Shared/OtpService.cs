using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Caching.Distributed;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Email;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Auth;

/// <summary>Email OTPs for verification and password reset (BR-02): 6 digits, hashed, single use, 5 attempts.</summary>
public sealed partial class OtpService(
    IAuthOtpRepository otpRepository,
    IEmailSender emailSender,
    IUnitOfWork unitOfWork,
    IDistributedCache cache,
    AuthOptions options,
    TimeProvider clock,
    ILogger<OtpService> logger)
{
    /// <summary>True while the latest code of <paramref name="purpose"/> is younger than the resend cooldown.</summary>
    public async Task<bool> IsCoolingDownAsync(Guid userId, string purpose, DateTime now, CancellationToken cancellationToken)
    {
        var latest = await otpRepository.GetLatestAsync(userId, purpose, cancellationToken);
        return latest is not null && now - latest.CreatedAt < options.OtpResendCooldown;
    }

    /// <summary>
    /// Resend cooldown kept per email address, before looking the account up, so an unknown email gets exactly the
    /// same answers as a registered one (BR-06). Returns 0 and starts a new cooldown when a code may be requested,
    /// otherwise the seconds left.
    /// </summary>
    public async Task<int> ClaimRequestSlotAsync(string email, string purpose, CancellationToken cancellationToken)
    {
        var key = $"auth:otp-request:{purpose}:{AuthRules.Sha256(User.NormalizeEmail(email))}";
        var now = clock.GetUtcNow().UtcDateTime;
        var stored = await cache.GetStringAsync(key, cancellationToken);
        if (stored is not null && long.TryParse(stored, NumberStyles.None, CultureInfo.InvariantCulture, out var ticks))
        {
            var left = options.OtpResendCooldown - (now - new DateTime(ticks, DateTimeKind.Utc));
            if (left > TimeSpan.Zero)
            {
                return (int)Math.Ceiling((left < options.OtpResendCooldown ? left : options.OtpResendCooldown).TotalSeconds);
            }
        }
        await cache.SetStringAsync(key, now.Ticks.ToString(CultureInfo.InvariantCulture),
            new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = options.OtpResendCooldown }, cancellationToken);
        return 0;
    }

    /// <summary>
    /// Issues and saves a new code unless one was sent within the cooldown, then emails it in the background.
    /// BR-06: the request answers as fast as for an unknown email; waiting for the mail server here would let the
    /// response time reveal whether an account exists.
    /// </summary>
    public async Task IssueAndSendIfCooledDownAsync(User user, string purpose, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        if (await IsCoolingDownAsync(user.Id, purpose, now, cancellationToken))
        {
            return;
        }
        var code = await IssueAsync(user, purpose, now, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        SendInBackground(user.Email, code, purpose);
    }

    private void SendInBackground(string email, string code, string purpose) =>
        _ = Task.Run(async () =>
        {
            try
            {
                await emailSender.SendOtpAsync(email, code, purpose, CancellationToken.None);
            }
            catch (Exception exception)
            {
                LogSendFailure(logger, exception, purpose);
            }
        });

    [LoggerMessage(Level = LogLevel.Error, Message = "Sending the {Purpose} OTP email failed.")]
    private static partial void LogSendFailure(ILogger logger, Exception exception, string purpose);

    /// <summary>Adds a new code (not saved yet); it supersedes every open code of the same purpose.</summary>
    public async Task<string> IssueAsync(User user, string purpose, DateTime now, CancellationToken cancellationToken)
    {
        foreach (var open in await otpRepository.ListOpenAsync(user.Id, purpose, cancellationToken))
        {
            open.Consume(now);
        }
        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6", null);
        await otpRepository.AddAsync(
            new AuthOtp(Guid.NewGuid(), user.Id, purpose, Hash(user.Id, purpose, code), now, options.OtpLifetime),
            cancellationToken);
        return code;
    }

    /// <summary>The latest usable code if <paramref name="code"/> matches it; a wrong code counts as a failed attempt (MSG09).</summary>
    public async Task<AuthOtp> CheckAsync(User user, string purpose, string? code, CancellationToken cancellationToken)
    {
        var otp = await otpRepository.GetLatestAsync(user.Id, purpose, cancellationToken);
        if (otp is null || !otp.IsUsable(clock.GetUtcNow().UtcDateTime))
        {
            throw AuthRules.OtpFailed();
        }
        var candidate = (code ?? string.Empty).Trim();
        var expected = Encoding.UTF8.GetBytes(otp.CodeHash);
        var actual = Encoding.UTF8.GetBytes(Hash(user.Id, purpose, candidate));
        if (candidate.Length != 6 || !CryptographicOperations.FixedTimeEquals(expected, actual))
        {
            otp.RegisterFailedAttempt();
            await unitOfWork.SaveChangesAsync(cancellationToken);
            throw AuthRules.OtpFailed();
        }
        return otp;
    }

    /// <summary>Emails the code; false when sending failed (UC-01/UC-04 exception flow: the user is told to retry).</summary>
    public async Task<bool> TrySendAsync(string email, string code, string purpose, CancellationToken cancellationToken)
    {
        try
        {
            await emailSender.SendOtpAsync(email, code, purpose, cancellationToken);
            return true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return false;
        }
    }

    private static string Hash(Guid userId, string purpose, string code) => AuthRules.Sha256($"{userId:N}:{purpose}:{code}");
}
