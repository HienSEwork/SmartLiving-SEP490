using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Email;

namespace SmartLiving.Api.Features.Auth;

/// <summary>
/// UC-04 / UC-05 postcondition: "A confirmation notice is sent to the user's email" after the password is reset or changed.
/// Sent in the background once the change is saved: a slow or failing mail server never fails or delays the change itself.
/// </summary>
public sealed partial class PasswordNoticeService(IEmailSender emailSender, ILogger<PasswordNoticeService> logger)
{
    public const string Changed = "CHANGED";
    public const string Reset = "RESET";

    public void SendInBackground(User user, string how, DateTime changedAtUtc)
    {
        var (email, name) = (user.Email, user.DisplayName);
        _ = Task.Run(async () =>
        {
            try
            {
                await emailSender.SendPasswordChangedAsync(email, name, how, changedAtUtc, CancellationToken.None);
            }
            catch (Exception exception)
            {
                LogSendFailure(logger, exception, how);
            }
        });
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Sending the password {How} notice email failed.")]
    private static partial void LogSendFailure(ILogger logger, Exception exception, string how);
}
