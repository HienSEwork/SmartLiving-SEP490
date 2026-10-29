using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Logging;

namespace SmartLiving.Infrastructure.Email;

public interface IEmailSender
{
    /// <param name="purpose">EMAIL_VERIFICATION or PASSWORD_RESET; selects the email wording.</param>
    Task SendOtpAsync(string email, string code, string purpose, CancellationToken cancellationToken);
}

public sealed class EmailOptions
{
    public const string Section = "Email";

    /// <summary><c>Log</c> (development: OTP written to the application log) or <c>Smtp</c>.</summary>
    public string Provider { get; init; } = "Log";
    public string FromAddress { get; init; } = "no-reply@smartliving.local";
    public string FromName { get; init; } = "SmartLiving";
    public string SmtpHost { get; init; } = string.Empty;
    public int SmtpPort { get; init; } = 587;
    public bool SmtpEnableSsl { get; init; } = true;
    public string SmtpUsername { get; init; } = string.Empty;
    public string SmtpPassword { get; init; } = string.Empty;
}

internal static class OtpEmailTemplate
{
    public static (string Subject, string Body) Build(string code, string purpose) => purpose switch
    {
        "PASSWORD_RESET" => ("SmartLiving password reset code",
            $"Your SmartLiving password reset code is {code}. It expires in 5 minutes. If you did not request this, ignore this email."),
        _ => ("Xác thực email SmartLiving của bạn",
            $"Your SmartLiving verification code is {code}. It expires in 5 minutes."),
    };
}

/// <summary>DEVELOPMENT ONLY: writes the OTP to the log instead of sending mail. Never enable in production.</summary>
public sealed partial class LogEmailSender(ILogger<LogEmailSender> logger) : IEmailSender
{
    public Task SendOtpAsync(string email, string code, string purpose, CancellationToken cancellationToken)
    {
        LogOtp(logger, purpose, email, code);
        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "[DEV EMAIL] {Purpose} OTP for {Email}: {Code}")]
    private static partial void LogOtp(ILogger logger, string purpose, string email, string code);
}

public sealed class SmtpEmailSender(EmailOptions options) : IEmailSender
{
    public async Task SendOtpAsync(string email, string code, string purpose, CancellationToken cancellationToken)
    {
        var (subject, body) = OtpEmailTemplate.Build(code, purpose);
        using var message = new MailMessage(new MailAddress(options.FromAddress, options.FromName), new MailAddress(email))
        {
            Subject = subject,
            Body = body,
        };
        using var client = new SmtpClient(options.SmtpHost, options.SmtpPort)
        {
            EnableSsl = options.SmtpEnableSsl,
            Credentials = string.IsNullOrEmpty(options.SmtpUsername)
                ? null
                : new NetworkCredential(options.SmtpUsername, options.SmtpPassword),
        };
        await client.SendMailAsync(message, cancellationToken);
    }
}
