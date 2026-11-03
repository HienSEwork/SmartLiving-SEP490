using System.Security.Cryptography;
using System.Text;

namespace SmartLiving.Api.Features.Technicians;

/// <summary>One-time invitation tokens: 32 random bytes sent in the link, only their SHA-256 hash is stored.</summary>
internal static class InvitationTokens
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    public static (string Token, string Hash) Create()
    {
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        return (token, Hash(token));
    }

    public static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();

    /// <summary>"ng***@gmail.com": enough for the technician to recognise the address on a public page.</summary>
    public static string MaskEmail(string email)
    {
        var at = email.IndexOf('@', StringComparison.Ordinal);
        if (at <= 0)
        {
            return "***";
        }
        return email[..Math.Min(2, at)] + "***" + email[at..];
    }
}
