using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;

namespace SmartLiving.Infrastructure.Zalo;

/// <summary>
/// Zalo Bot settings (section <c>Zalo</c>). The token is a secret: user-secrets locally, <c>ZALO_BOT_TOKEN</c> in the
/// server's .env; never in appsettings files. Both values empty means the Zalo channel is switched off.
/// </summary>
public sealed class ZaloOptions
{
    public const string Section = "Zalo";

    public string? BotToken { get; set; }

    /// <summary>Chats that receive urgent alerts, separated by commas (from the bot's getUpdates).</summary>
    public string? ChatIds { get; set; }

    public string ApiBaseUrl { get; set; } = "https://bot-api.zaloplatforms.com";

    public IReadOnlyList<string> Recipients() =>
        (ChatIds ?? string.Empty).Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}

/// <summary>Urgent alerts to the operators' Zalo chats. Sending never fails the caller's business action (CR12).</summary>
public interface IZaloAlertSender
{
    Task SendAsync(string text, CancellationToken cancellationToken);
}

/// <summary>Calls <c>sendMessage</c> of the Zalo Bot API (https://bot.zaloplatforms.com/docs/apis/sendMessage/).</summary>
public sealed partial class ZaloBotAlertSender(HttpClient http, ZaloOptions options, ILogger<ZaloBotAlertSender> logger) : IZaloAlertSender
{
    private const int MaxTextLength = 2000;

    public async Task SendAsync(string text, CancellationToken cancellationToken)
    {
        var chats = options.Recipients();
        if (string.IsNullOrWhiteSpace(options.BotToken) || chats.Count == 0)
        {
            return;
        }
        // The token is part of the address: this client has HTTP logging removed and errors below never print the URL.
        var address = new Uri($"{options.ApiBaseUrl.TrimEnd('/')}/bot{options.BotToken.Trim()}/sendMessage");
        var body = text.Length > MaxTextLength ? text[..MaxTextLength] : text;

        foreach (var chat in chats)
        {
            try
            {
                using var response = await http.PostAsJsonAsync(address, new { chat_id = chat, text = body }, cancellationToken);
                var result = response.IsSuccessStatusCode
                    ? await response.Content.ReadFromJsonAsync<ZaloReply>(cancellationToken)
                    : null;
                if (result is not { Ok: true })
                {
                    LogRefused(logger, (int)response.StatusCode, result?.Description);
                }
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                LogFailed(logger, exception.GetType().Name);
            }
        }
    }

    private sealed record ZaloReply(
        [property: JsonPropertyName("ok")] bool Ok,
        [property: JsonPropertyName("description")] string? Description);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Zalo refused the alert (HTTP {Status}): {Description}")]
    private static partial void LogRefused(ILogger logger, int status, string? description);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Zalo alert could not be sent ({Error}).")]
    private static partial void LogFailed(ILogger logger, string error);
}
