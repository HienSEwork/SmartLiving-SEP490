using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using SmartLiving.Api.Common;

namespace SmartLiving.Api.Features.Auth;

public static class CurrentSessionExtensions
{
    /// <summary>User id, token id (<c>jti</c>) and expiry (<c>exp</c>) of the access token of this request.</summary>
    public static CurrentSession GetCurrentSession(this ClaimsPrincipal user)
    {
        var jti = user.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
        var exp = user.FindFirst(JwtRegisteredClaimNames.Exp)?.Value;
        DateTime? expiresAt = long.TryParse(exp, out var seconds)
            ? DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime
            : null;
        return new CurrentSession(user.GetUserId(), jti, expiresAt);
    }
}
