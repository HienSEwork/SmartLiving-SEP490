using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using SmartLiving.Api.Features.Auth;

namespace SmartLiving.Api.Common;

/// <summary>Reads the claims issued by the BLL token service (sub, jti, exp, role).</summary>
public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var id) ? id : Guid.Empty;

    /// <summary>User id (<c>sub</c>) and role (<c>role</c>) of the caller.</summary>
    public static Actor GetActor(this ClaimsPrincipal user) =>
        new(user.GetUserId(), user.FindFirst("role")?.Value ?? string.Empty);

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
