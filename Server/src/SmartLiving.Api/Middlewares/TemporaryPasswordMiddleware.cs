using SmartLiving.Api.Common;
using SmartLiving.Api.Common.Localization;
using SmartLiving.Infrastructure.Security;

namespace SmartLiving.Api.Middlewares;

/// <summary>
/// UC-21 / UC-05: a session opened with the temporary password of an account an owner created may only use the sign-in
/// routes (read itself, change the password, refresh, sign out). Everything else waits for the holder's own password.
/// </summary>
public sealed class TemporaryPasswordMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.User.HasClaim(c => c.Type == JwtTokenService.PasswordChangeClaim)
            || context.Request.Path.StartsWithSegments("/api/v1/auth"))
        {
            await next(context);
            return;
        }
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        await context.Response.WriteAsJsonAsync(ErrorResponse.From("PASSWORD_CHANGE_REQUIRED",
            MessageLocalizer.Localize("Bạn đang dùng mật khẩu tạm. Hãy đổi mật khẩu để tiếp tục.", context)!));
    }
}
