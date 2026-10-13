using System.Security.Cryptography;
using System.Text;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Email;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Auth;

/// <summary>Email OTPs for verification and password reset (BR-02): 6 digits, hashed, single use, 5 attempts.</summary>
public sealed class OtpService(
    IAuthOtpRepository otpRepository,
    IEmailSender emailSender,
    IUnitOfWork unitOfWork,
    AuthOptions options,
    TimeProvider clock)
{
    /// <summary>True while the latest code of <paramref name="purpose"/> is younger than the resend cooldown.</summary>
    public async Task<bool> IsCoolingDownAsync(Guid userId, string purpose, DateTime now, CancellationToken cancellationToken)
    {
        var latest = await otpRepository.GetLatestAsync(userId, purpose, cancellationToken);
        return latest is not null && now - latest.CreatedAt < options.OtpResendCooldown;
    }

    /// <summary>Issues, saves and emails a new code unless one was sent within the cooldown.</summary>
    public async Task IssueAndSendIfCooledDownAsync(User user, string purpose, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        if (await IsCoolingDownAsync(user.Id, purpose, now, cancellationToken))
        {
            return;
        }
        var code = await IssueAsync(user, purpose, now, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await TrySendAsync(user.Email, code, purpose, cancellationToken);
    }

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
