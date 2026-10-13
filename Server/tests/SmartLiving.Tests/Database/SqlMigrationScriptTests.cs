using SmartLiving.Infrastructure.Persistence.Database;
using SmartLiving.Infrastructure.Security;
using Xunit;

namespace SmartLiving.Tests.Database;

/// <summary>Guards the DB/migrations and DB/seeds conventions without needing SQL Server.</summary>
public sealed class SqlMigrationScriptTests
{
    [Theory]
    [InlineData(SqlMigrationRunner.MigrationKind)]
    [InlineData(SqlMigrationRunner.SeedKind)]
    public void ScriptsAreEmbeddedWithContiguousVersionsFromOne(string kind)
    {
        var scripts = SqlMigrationRunner.LoadScripts(kind);

        Assert.NotEmpty(scripts);
        Assert.Equal(Enumerable.Range(1, scripts.Count), scripts.Select(s => s.Version));
    }

    [Fact]
    public void FirstMigrationIsAuthentication()
    {
        var first = SqlMigrationRunner.LoadScripts(SqlMigrationRunner.MigrationKind)[0];

        Assert.Equal("V1_Authentication.sql", first.FileName);
        Assert.Contains("CREATE TABLE [Users]", first.Sql, StringComparison.Ordinal);
    }

    [Fact]
    public void MigrationsContainNoDemoAccounts()
    {
        foreach (var script in SqlMigrationRunner.LoadScripts(SqlMigrationRunner.MigrationKind))
        {
            Assert.DoesNotContain("@smartliving.local", script.Sql, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void SeedPasswordHashMatchesDemoPassword()
    {
        var seed = SqlMigrationRunner.LoadScripts(SqlMigrationRunner.SeedKind)[0].Sql;
        var hash = seed[seed.IndexOf("PBKDF2-SHA512$", StringComparison.Ordinal)..].Split('\'')[0];

        Assert.True(new Pbkdf2PasswordHasher().Verify(DatabaseInitializer.DemoPassword, hash));
    }
}
