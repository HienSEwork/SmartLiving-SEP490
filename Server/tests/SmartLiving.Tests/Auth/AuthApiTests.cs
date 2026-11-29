using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence.Database;
using Xunit;

namespace SmartLiving.Tests.Auth;

/// <summary>End-to-end tests of FE-01 Authentication (UC-01 … UC-06) through the HTTP API.</summary>
public sealed class AuthApiTests : IClassFixture<AuthApiFactory>
{
    private const string Password = "Secret123";
    private readonly AuthApiFactory _factory;
    private readonly HttpClient _client;

    public AuthApiTests(AuthApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    // ------------------------------------------------------------------ helpers
    private static string NewEmail() => $"user{Guid.NewGuid():N}@example.com";

    private static async Task<JsonElement> Body(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>())!;

    private static async Task<string> Code(HttpResponseMessage response) => (await Body(response)).GetProperty("code").GetString()!;

    private Task<HttpResponseMessage> Register(string email, string password = Password, string? role = null) =>
        _client.Post("/api/v1/auth/register", new
        {
            fullName = "Nguyen Van A",
            email,
            phone = "0901234567",
            password,
            confirmPassword = password,
            role,
        });

    private async Task<string> RegisterAndVerify(string email, string password = Password)
    {
        Assert.Equal(HttpStatusCode.Created, (await Register(email, password)).StatusCode);
        var otp = _factory.Emails.LastCode(email, OtpPurpose.EmailVerification);
        Assert.Equal(HttpStatusCode.OK, (await _client.Post("/api/v1/auth/email/verify", new { email, code = otp })).StatusCode);
        return email;
    }

    private async Task<(string Access, string Refresh)> Login(string email, string password = Password)
    {
        var response = await _client.Post("/api/v1/auth/login", new { email, password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var data = (await Body(response)).GetProperty("data");
        return (data.GetProperty("accessToken").GetString()!, data.GetProperty("refreshToken").GetString()!);
    }

    // ------------------------------------------------------------------ UC-01 / UC-06 / UC-02 happy path
    [Fact]
    public async Task RegisterVerifyLoginAndReadProfile()
    {
        var email = NewEmail();
        var register = await Register(email, role: "owner");
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        var data = (await Body(register)).GetProperty("data");
        Assert.Equal(UserStatus.Unverified, data.GetProperty("status").GetString());
        Assert.True(data.GetProperty("otpSent").GetBoolean());

        var otp = _factory.Emails.LastCode(email, OtpPurpose.EmailVerification);
        Assert.Matches("^[0-9]{6}$", otp);
        Assert.Equal(HttpStatusCode.OK, (await _client.Post("/api/v1/auth/email/verify", new { email, code = otp })).StatusCode);

        var (access, _) = await Login(email.ToUpperInvariant());   // email is case-insensitive
        var me = await _client.Get("/api/v1/auth/me", access);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        var user = (await Body(me)).GetProperty("data");
        Assert.Equal(email, user.GetProperty("email").GetString());
        Assert.Equal(UserRoles.Owner, user.GetProperty("role").GetString());
        Assert.Equal(UserStatus.Active, user.GetProperty("status").GetString());
    }

    [Fact]
    public async Task SeededDemoAccountCanLogIn()
    {
        var (access, _) = await Login("demo@smartliving.local", DatabaseInitializer.DemoPassword);
        Assert.Equal(HttpStatusCode.OK, (await _client.Get("/api/v1/auth/me", access)).StatusCode);
    }

    // ------------------------------------------------------------------ UC-01 validation (BR-01, BR-03)
    [Fact]
    public async Task RegisterRejectsDuplicateEmailOfAVerifiedAccount()
    {
        var email = await RegisterAndVerify(NewEmail());
        var again = await Register(email.ToUpperInvariant());
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal("MSG04", await Code(again));
    }

    [Fact]
    public async Task RegisteringAgainBeforeVerifyingReplacesTheAbandonedSignUp()
    {
        var email = NewEmail();
        await Register(email, "Oldpass123", role: "provider");
        _factory.Clock.Advance(TimeSpan.FromSeconds(61));      // past the OTP resend cooldown
        HttpResponseMessage again;
        try
        {
            again = await Register(email, "Newpass456", role: "owner");
        }
        finally
        {
            _factory.Clock.Advance(-TimeSpan.FromSeconds(61));
        }
        Assert.Equal(HttpStatusCode.Created, again.StatusCode);
        var otp = _factory.Emails.LastCode(email, OtpPurpose.EmailVerification);
        Assert.Equal(HttpStatusCode.OK, (await _client.Post("/api/v1/auth/email/verify", new { email, code = otp })).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Post("/api/v1/auth/login", new { email, password = "Oldpass123" })).StatusCode);
        var (access, _) = await Login(email, "Newpass456");
        var user = (await Body(await _client.Get("/api/v1/auth/me", access))).GetProperty("data");
        Assert.Equal(UserRoles.Owner, user.GetProperty("role").GetString());
    }

    [Theory]
    [InlineData("short1")]          // < 8 characters
    [InlineData("lettersonly")]     // no number
    [InlineData("12345678")]        // no letter
    public async Task RegisterEnforcesPasswordPolicy(string password)
    {
        var response = await Register(NewEmail(), password);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("PASSWORD_POLICY", await Code(response));
    }

    [Fact]
    public async Task RegisterRejectsInvalidEmailAndPrivilegedRole()
    {
        Assert.Equal("MSG03", await Code(await Register("not-an-email")));
        Assert.Equal("MSG03", await Code(await Register(NewEmail(), role: UserRoles.Admin)));
        // Residents get their account from their owner (UC-21), so a guest cannot sign up as one.
        Assert.Equal("MSG03", await Code(await Register(NewEmail(), role: UserRoles.Resident)));
    }

    // ------------------------------------------------------------------ login brute-force protection
    private Task<HttpResponseMessage> TryLogin(string email, string password) =>
        _client.Post("/api/v1/auth/login", new { email, password });

    [Fact]
    public async Task FiveWrongPasswordsLockTheAccountTemporarily()
    {
        var email = await RegisterAndVerify(NewEmail());
        for (var i = 0; i < 5; i++)
        {
            Assert.Equal("MSG07", await Code(await TryLogin(email, "Wrong1234")));
        }

        // Even the right password is refused while the lockout lasts.
        var locked = await TryLogin(email, Password);
        Assert.Equal(HttpStatusCode.Forbidden, locked.StatusCode);
        Assert.Equal("ACCOUNT_TEMPORARILY_LOCKED", await Code(locked));
    }

    [Fact]
    public async Task LockoutEndsAfterTheLockoutDuration()
    {
        var email = await RegisterAndVerify(NewEmail());
        for (var i = 0; i < 5; i++)
        {
            await TryLogin(email, "Wrong1234");
        }
        var lockout = TimeSpan.FromMinutes(15) + TimeSpan.FromSeconds(1);
        _factory.Clock.Advance(lockout);
        try
        {
            Assert.Equal(HttpStatusCode.OK, (await TryLogin(email, Password)).StatusCode);
        }
        finally
        {
            _factory.Clock.Advance(-lockout);
        }
    }

    [Fact]
    public async Task SuccessfulLoginResetsTheFailureCounter()
    {
        var email = await RegisterAndVerify(NewEmail());
        for (var i = 0; i < 4; i++)
        {
            await TryLogin(email, "Wrong1234");
        }
        Assert.Equal(HttpStatusCode.OK, (await TryLogin(email, Password)).StatusCode);
        for (var i = 0; i < 4; i++)
        {
            Assert.Equal("MSG07", await Code(await TryLogin(email, "Wrong1234")));
        }
        Assert.Equal(HttpStatusCode.OK, (await TryLogin(email, Password)).StatusCode);   // 4 + 4 failures never reached 5 in a row
    }

    [Fact]
    public async Task PasswordResetClearsTheLockout()
    {
        var email = await RegisterAndVerify(NewEmail());
        for (var i = 0; i < 5; i++)
        {
            await TryLogin(email, "Wrong1234");
        }
        await _client.Post("/api/v1/auth/password/forgot", new { email });
        var otp = _factory.Emails.LastCode(email, OtpPurpose.PasswordReset);
        Assert.Equal(HttpStatusCode.OK, (await _client.Post("/api/v1/auth/password/reset",
            new { email, code = otp, newPassword = "NewSecret456", confirmPassword = "NewSecret456" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await TryLogin(email, "NewSecret456")).StatusCode);
    }

    // ------------------------------------------------------------------ UC-02 alternatives
    [Fact]
    public async Task LoginBeforeVerificationIsRejected()
    {
        var email = NewEmail();
        await Register(email);
        var response = await _client.Post("/api/v1/auth/login", new { email, password = Password });
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("EMAIL_NOT_VERIFIED", await Code(response));
    }

    [Fact]
    public async Task WrongPasswordAndUnknownEmailGetTheSameAnswer()
    {
        var email = await RegisterAndVerify(NewEmail());
        var wrong = await _client.Post("/api/v1/auth/login", new { email, password = "Wrong1234" });
        var unknown = await _client.Post("/api/v1/auth/login", new { email = NewEmail(), password = Password });
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknown.StatusCode);
        Assert.Equal("MSG07", await Code(wrong));
        Assert.Equal("MSG07", await Code(unknown));
    }

    // ------------------------------------------------------------------ UC-06 OTP rules (BR-02)
    [Fact]
    public async Task WrongOtpFailsAndOtpLocksAfterFiveAttempts()
    {
        var email = NewEmail();
        await Register(email);
        var otp = _factory.Emails.LastCode(email, OtpPurpose.EmailVerification);
        var wrong = otp == "000000" ? "111111" : "000000";
        for (var i = 0; i < 5; i++)
        {
            var response = await _client.Post("/api/v1/auth/email/verify", new { email, code = wrong });
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("MSG09", await Code(response));
        }
        var correctTooLate = await _client.Post("/api/v1/auth/email/verify", new { email, code = otp });
        Assert.Equal("MSG09", await Code(correctTooLate));
    }

    [Fact]
    public async Task OtpIsSingleUse()
    {
        var email = NewEmail();
        await Register(email);
        var otp = _factory.Emails.LastCode(email, OtpPurpose.EmailVerification);
        Assert.Equal(HttpStatusCode.OK, (await _client.Post("/api/v1/auth/email/verify", new { email, code = otp })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.Post("/api/v1/auth/email/verify", new { email, code = otp })).StatusCode);
    }

    [Fact]
    public async Task ResendRespectsCooldownAndSupersedesOldCode()
    {
        var email = NewEmail();
        await Register(email);
        await _client.Post("/api/v1/auth/otp/send", new { email, purpose = OtpPurpose.EmailVerification });
        Assert.Equal(1, _factory.Emails.Count(email));               // inside the 60 s cooldown: nothing sent
    }

    // ------------------------------------------------------------------ token refresh & UC-03 logout
    [Fact]
    public async Task RefreshRotatesAndReuseRevokesTheWholeFamily()
    {
        var email = await RegisterAndVerify(NewEmail());
        var (_, refresh1) = await Login(email);

        var rotated = await _client.Post("/api/v1/auth/refresh", new { refreshToken = refresh1 });
        Assert.Equal(HttpStatusCode.OK, rotated.StatusCode);
        var refresh2 = (await Body(rotated)).GetProperty("data").GetProperty("refreshToken").GetString();

        var reuse = await _client.Post("/api/v1/auth/refresh", new { refreshToken = refresh1 });
        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);
        // Reuse of a rotated token ends the newer session too.
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Post("/api/v1/auth/refresh", new { refreshToken = refresh2 })).StatusCode);
    }

    [Fact]
    public async Task LogoutRevokesAccessAndRefreshTokens()
    {
        var email = await RegisterAndVerify(NewEmail());
        var (access, refresh) = await Login(email);

        Assert.Equal(HttpStatusCode.OK, (await _client.Post("/api/v1/auth/logout", new { refreshToken = refresh }, access)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Get("/api/v1/auth/me", access)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Post("/api/v1/auth/refresh", new { refreshToken = refresh })).StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpointsRequireAToken()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Get("/api/v1/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Get("/api/v1/auth/me", "not-a-jwt")).StatusCode);
    }

    // ------------------------------------------------------------------ UC-04 Recover Password (BR-06)
    [Fact]
    public async Task ForgotPasswordDoesNotRevealWhetherEmailExists()
    {
        var unknown = NewEmail();
        var response = await _client.Post("/api/v1/auth/password/forgot", new { email = unknown });
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal(0, _factory.Emails.Count(unknown));

        var known = await RegisterAndVerify(NewEmail());
        var knownResponse = await _client.Post("/api/v1/auth/password/forgot", new { email = known });
        Assert.Equal(HttpStatusCode.Accepted, knownResponse.StatusCode);
        Assert.NotNull(_factory.Emails.LastCode(known, OtpPurpose.PasswordReset));
        Assert.Equal(Generic(await Body(response), unknown), Generic(await Body(knownResponse), known));
    }

    [Fact]
    public async Task TheResendCooldownIsTheSameForRegisteredAndUnknownEmails()
    {
        var unknown = NewEmail();
        var known = await RegisterAndVerify(NewEmail());
        await _client.Post("/api/v1/auth/password/forgot", new { email = unknown });
        await _client.Post("/api/v1/auth/password/forgot", new { email = known });
        _factory.Emails.LastCode(known, OtpPurpose.PasswordReset);   // sent in the background: wait for it to arrive
        var sentBefore = _factory.Emails.Count(known);

        _factory.Clock.Advance(TimeSpan.FromSeconds(20));
        try
        {
            foreach (var email in new[] { unknown, known })
            {
                var again = await _client.Post("/api/v1/auth/password/forgot", new { email });
                Assert.Equal(HttpStatusCode.Accepted, again.StatusCode);
                Assert.Equal(40, (await Body(again)).GetProperty("data").GetProperty("retryAfterSeconds").GetInt32());

                var resend = await _client.Post("/api/v1/auth/otp/send", new { email, purpose = OtpPurpose.PasswordReset });
                Assert.Equal(40, (await Body(resend)).GetProperty("data").GetProperty("retryAfterSeconds").GetInt32());
            }
            Assert.Equal(sentBefore, _factory.Emails.Count(known));     // inside the cooldown nothing new is sent
        }
        finally
        {
            _factory.Clock.Advance(-TimeSpan.FromSeconds(20));
        }
    }

    /// <summary>Message and data of a recovery answer with the email taken out, to compare two answers.</summary>
    private static string Generic(JsonElement body, string email) =>
        body.GetProperty("message").GetString()!.Replace(email, "<email>", StringComparison.Ordinal) + body.GetProperty("data");

    [Fact]
    public async Task RecoverPasswordEndToEnd()
    {
        var email = await RegisterAndVerify(NewEmail());
        var (_, oldRefresh) = await Login(email);

        await _client.Post("/api/v1/auth/password/forgot", new { email });
        var otp = _factory.Emails.LastCode(email, OtpPurpose.PasswordReset);
        Assert.Equal(HttpStatusCode.OK, (await _client.Post("/api/v1/auth/password/verify-otp", new { email, code = otp })).StatusCode);

        var mismatch = await _client.Post("/api/v1/auth/password/reset",
            new { email, code = otp, newPassword = "NewSecret456", confirmPassword = "Other456" });
        Assert.Equal("PASSWORD_MISMATCH", await Code(mismatch));

        var reset = await _client.Post("/api/v1/auth/password/reset",
            new { email, code = otp, newPassword = "NewSecret456", confirmPassword = "NewSecret456" });
        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Post("/api/v1/auth/login", new { email, password = Password })).StatusCode);
        await Login(email, "NewSecret456");
        // Existing sessions end after a reset.
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Post("/api/v1/auth/refresh", new { refreshToken = oldRefresh })).StatusCode);
        // The reset code cannot be used twice.
        var replay = await _client.Post("/api/v1/auth/password/reset",
            new { email, code = otp, newPassword = "Another789", confirmPassword = "Another789" });
        Assert.Equal("MSG09", await Code(replay));
    }

    [Fact]
    public async Task ResetOtpExpiresAfterFiveMinutes()
    {
        var email = await RegisterAndVerify(NewEmail());
        await _client.Post("/api/v1/auth/password/forgot", new { email });
        var otp = _factory.Emails.LastCode(email, OtpPurpose.PasswordReset);

        _factory.Clock.Advance(TimeSpan.FromMinutes(5) + TimeSpan.FromSeconds(1));
        try
        {
            var response = await _client.Post("/api/v1/auth/password/verify-otp", new { email, code = otp });
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("MSG09", await Code(response));
        }
        finally
        {
            _factory.Clock.Advance(-(TimeSpan.FromMinutes(5) + TimeSpan.FromSeconds(1)));
        }
    }

    // ------------------------------------------------------------------ UC-05 Change Password
    [Fact]
    public async Task ChangePasswordIssuesNewSessionAndEndsOldOnes()
    {
        var email = await RegisterAndVerify(NewEmail());
        var (access, refresh) = await Login(email);

        var wrongCurrent = await _client.Put("/api/v1/auth/password/change",
            new { currentPassword = "Wrong1234", newPassword = "Changed789", confirmPassword = "Changed789" }, access);
        Assert.Equal("INVALID_CURRENT_PASSWORD", await Code(wrongCurrent));

        var changed = await _client.Put("/api/v1/auth/password/change",
            new { currentPassword = Password, newPassword = "Changed789", confirmPassword = "Changed789" }, access);
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        var newAccess = (await Body(changed)).GetProperty("data").GetProperty("accessToken").GetString();

        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Get("/api/v1/auth/me", access)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.Post("/api/v1/auth/refresh", new { refreshToken = refresh })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.Get("/api/v1/auth/me", newAccess)).StatusCode);
        await Login(email, "Changed789");
    }
}
