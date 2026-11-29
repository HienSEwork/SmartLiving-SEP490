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
    public async Task EveryFileTheDemoSeedPointsToIsCopiedIntoStorage()
    {
        var referenced = SqlMigrationRunner.LoadScripts(SqlMigrationRunner.SeedKind)
            .SelectMany(s => System.Text.RegularExpressions.Regex.Matches(s.Sql, "'(private/[^']+)'").Select(m => m.Groups[1].Value))
            .Distinct()
            .ToList();
        var root = Directory.CreateTempSubdirectory("sl-seed-").FullName;
        try
        {
            await DatabaseInitializer.SeedDemoFilesAsync(root, CancellationToken.None);

            Assert.NotEmpty(referenced);
            Assert.All(referenced, path => Assert.True(File.Exists(Path.Combine(root, path)), path));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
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
