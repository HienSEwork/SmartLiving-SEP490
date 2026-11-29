using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using SmartLiving.Api.Common.Localization;
using SmartLiving.Infrastructure.Persistence.Database;
using SmartLiving.Tests.Auth;
using Xunit;

namespace SmartLiving.Tests.Localization;

/// <summary>Response messages follow the web app's language switch (Accept-Language), Vietnamese by default.</summary>
public sealed partial class MessageLocalizerTests(AuthApiFactory factory) : IClassFixture<AuthApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Theory]
    [InlineData("Email hoặc mật khẩu không đúng.", "Wrong email or password.")]
    // A template: the inserted record name is a catalog text too.
    [InlineData("Không tìm thấy phòng trọ.", "Could not find the room.")]
    [InlineData("Phòng A101 đang bảo trì, chưa thể xếp người vào ở.", "Room A101 is under maintenance; nobody can move in yet.")]
    [InlineData("Vui lòng nhập số CCCD/CMND/hộ chiếu.", "Please enter ID card / passport number.")]
    // Built from two catalog texts.
    [InlineData("Không có hợp đồng nào đang hiệu lực trong kỳ 10/2026, nên không có khoản thu nào để tạo. Hãy kiểm tra hợp đồng thuê (đã kích hoạt, thời hạn bao gồm kỳ này).",
        "No contract is in force in period 10/2026, so there are no dues to create. Check the rental contracts (activated, with a term that includes this period).")]
    // Not in the catalog: left as it is.
    [InlineData("Một câu mới chưa dịch.", "Một câu mới chưa dịch.")]
    public void MessagesAreTranslatedToEnglish(string vietnamese, string english) =>
        Assert.Equal(english, MessageLocalizer.ToEnglish(vietnamese));

    [Fact]
    public void EveryCatalogEntryKeepsItsPlaceholders()
    {
        using var stream = typeof(MessageLocalizer).Assembly.GetManifestResourceStream("SmartLiving.Api.Localization.messages.en.json");
        Assert.NotNull(stream);
        var rows = JsonSerializer.Deserialize<JsonElement>(stream).EnumerateArray().ToList();
        Assert.True(rows.Count > 500);
        foreach (var row in rows)
        {
            var vi = row.GetProperty("vi").GetString()!;
            var en = row.GetProperty("en").GetString()!;
            if (en.Length > 0)      // an empty English text means "not translated yet": the message stays Vietnamese
            {
                Assert.Equal(Holes(vi), Holes(en));
            }
        }
    }

    private static string[] Holes(string text) => Hole().Matches(text).Select(m => m.Value).Distinct().Order().ToArray();

    [GeneratedRegex(@"\{\d+\}")]
    private static partial Regex Hole();

    private async Task<JsonElement> Post(string path, object body, string? language)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body) };
        if (language is not null)
        {
            request.Headers.AcceptLanguage.ParseAdd(language);
        }
        using var response = await _client.SendAsync(request);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    [Theory]
    [InlineData(null, "Email hoặc mật khẩu không đúng.")]
    [InlineData("vi-VN,vi;q=0.9,en;q=0.8", "Email hoặc mật khẩu không đúng.")]
    [InlineData("en", "Wrong email or password.")]
    [InlineData("en-US,en;q=0.9", "Wrong email or password.")]
    public async Task ErrorsFollowTheRequestedLanguage(string? language, string expected)
    {
        var body = await Post("/api/v1/auth/login", new { email = "khong-ton-tai@example.com", password = "sai-mat-khau-1" }, language);
        Assert.Equal(expected, body.GetProperty("message").GetString());
    }

    [Fact]
    public async Task SuccessMessagesAndSignInChallengesAreTranslatedToo()
    {
        using var login = await _client.Post("/api/v1/auth/login", new { email = "demo@smartliving.local", password = DatabaseInitializer.DemoPassword });
        var data = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
        using var logout = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/logout")
        {
            Content = JsonContent.Create(new { refreshToken = data.GetProperty("refreshToken").GetString() }),
        };
        logout.Headers.Authorization = new("Bearer", data.GetProperty("accessToken").GetString());
        logout.Headers.AcceptLanguage.ParseAdd("en");
        using var loggedOut = await _client.SendAsync(logout);
        Assert.Equal("You have signed out.", (await loggedOut.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("message").GetString());

        using var anonymous = new HttpRequestMessage(HttpMethod.Get, "/api/v1/residents");
        anonymous.Headers.AcceptLanguage.ParseAdd("en");
        using var challenged = await _client.SendAsync(anonymous);
        Assert.Equal(HttpStatusCode.Unauthorized, challenged.StatusCode);
        Assert.Equal("Please sign in to continue.", (await challenged.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("message").GetString());
    }
}
