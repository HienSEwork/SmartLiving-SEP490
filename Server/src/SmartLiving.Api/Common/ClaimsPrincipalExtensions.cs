using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace SmartLiving.Api.Common;

/// <summary>Reads the caller's claims issued by the token service (sub, role).</summary>
public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var id) ? id : Guid.Empty;

    /// <summary>User id (<c>sub</c>) and role (<c>role</c>) of the caller.</summary>
    public static Actor GetActor(this ClaimsPrincipal user) =>
        new(user.GetUserId(), user.FindFirst("role")?.Value ?? string.Empty);
}
