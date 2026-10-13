using SmartLiving.Infrastructure.Security;
using Xunit;

namespace SmartLiving.Tests.Auth;

public sealed class PasswordHasherTests
{
    private readonly Pbkdf2PasswordHasher _hasher = new();

    [Fact]
    public void HashIsSaltedAndVerifies()
    {
        var first = _hasher.Hash("Secret123");
        var second = _hasher.Hash("Secret123");

        Assert.NotEqual(first, second);
        Assert.StartsWith("PBKDF2-SHA512$", first, StringComparison.Ordinal);
        Assert.DoesNotContain("Secret123", first, StringComparison.Ordinal);
        Assert.True(_hasher.Verify("Secret123", first));
        Assert.False(_hasher.Verify("Secret124", first));
    }

    [Theory]
    [InlineData("")]
    [InlineData("DEMO_ONLY_NOT_A_REAL_HASH")]
    [InlineData("PBKDF2-SHA512$abc$AAAA$AAAA")]
    [InlineData("PBKDF2-SHA512$1000$not-base64$AAAA")]
    public void MalformedHashNeverVerifies(string stored) => Assert.False(_hasher.Verify("Secret123", stored));
}
