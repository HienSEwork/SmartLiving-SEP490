using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using SmartLiving.Domain.Entities;

namespace SmartLiving.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string Section = "Jwt";
    public const string DevelopmentKey = "SmartLiving-dev-signing-key-change-me-32ch";

    public string Issuer { get; init; } = "smartliving";
    public string Audience { get; init; } = "smartliving-clients";
    public string Key { get; init; } = DevelopmentKey;
    public int AccessTokenMinutes { get; init; } = 30;

    public SymmetricSecurityKey SigningKey() => new(Encoding.UTF8.GetBytes(Key));
}

public sealed record AccessToken(string Token, string TokenId, DateTime ExpiresAt);

public interface ITokenService
{
    AccessToken CreateAccessToken(User user);
}

/// <summary>Issues short-lived access tokens. Claims: sub, jti, email, name, role.</summary>
public sealed class JwtTokenService(JwtOptions options, TimeProvider clock) : ITokenService
{
    public AccessToken CreateAccessToken(User user)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var expires = now.AddMinutes(options.AccessTokenMinutes);
        var tokenId = Guid.NewGuid().ToString("N");
        var token = new JwtSecurityToken(
            issuer: options.Issuer,
            audience: options.Audience,
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, tokenId),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim("name", user.DisplayName),
                new Claim("role", user.Role),
            ],
            notBefore: now,
            expires: expires,
            signingCredentials: new SigningCredentials(options.SigningKey(), SecurityAlgorithms.HmacSha256));
        return new AccessToken(new JwtSecurityTokenHandler().WriteToken(token), tokenId, expires);
    }
}
