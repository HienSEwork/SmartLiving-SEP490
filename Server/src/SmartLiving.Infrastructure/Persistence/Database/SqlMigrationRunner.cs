using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;

namespace SmartLiving.Infrastructure.Persistence.Database;

/// <summary>
/// Applies the versioned SQL scripts in <c>DB/migrations</c> (schema) and, when enabled, <c>DB/seeds</c> (demo data)
/// on startup, Flyway style: <c>V{n}_{Description}.sql</c>, applied once in version order and recorded in
/// <c>dbo.__SchemaHistory</c>. An applied script must never be edited; add a new version instead.
/// </summary>
public sealed partial class SqlMigrationRunner(string connectionString, ILogger<SqlMigrationRunner> logger)
{
    public const string MigrationKind = "Migration";
    public const string SeedKind = "Seed";

    private const string ResourcePrefix = "SmartLiving.Db.";

    public async Task RunAsync(bool includeSeeds, CancellationToken cancellationToken)
    {
        await EnsureDatabaseExistsAsync(cancellationToken);

        var scripts = LoadScripts(MigrationKind);
        if (includeSeeds)
        {
            scripts.AddRange(LoadScripts(SeedKind));
        }

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await ExecuteAsync(connection, null, CreateHistoryTableSql, cancellationToken);

        // Serialise concurrent API instances; the lock is released when the connection closes.
        await ExecuteAsync(connection, null,
            "EXEC sp_getapplock @Resource = N'SmartLiving.SchemaMigration', @LockMode = 'Exclusive', @LockOwner = 'Session', @LockTimeout = 60000;",
            cancellationToken);

        var applied = await LoadHistoryAsync(connection, cancellationToken);
        var pending = 0;
        foreach (var script in scripts)
        {
            if (applied.TryGetValue((script.Kind, script.Version), out var checksum))
            {
                if (!string.Equals(checksum, script.Checksum, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException(
                        $"{script.Kind} {script.FileName} was changed after it was applied. " +
                        "Revert the edit and add a new V{n}_ script, or drop the local database to rebuild it.");
                }
                continue;
            }
            await ApplyAsync(connection, script, cancellationToken);
            pending++;
        }
        LogUpToDate(logger, pending, scripts.Count);
    }

    private async Task ApplyAsync(SqlConnection connection, Script script, CancellationToken cancellationToken)
    {
        var watch = Stopwatch.StartNew();
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);
        try
        {
            foreach (var batch in BatchSeparator().Split(script.Sql).Where(b => !string.IsNullOrWhiteSpace(b)))
            {
                await ExecuteAsync(connection, transaction, batch, cancellationToken);
            }
            await using var record = new SqlCommand(
                "INSERT INTO dbo.__SchemaHistory (Kind, Version, ScriptName, Checksum, AppliedAt, ExecutionMs) " +
                "VALUES (@kind, @version, @name, @checksum, SYSUTCDATETIME(), @ms);", connection, transaction);
            record.Parameters.AddWithValue("@kind", script.Kind);
            record.Parameters.AddWithValue("@version", script.Version);
            record.Parameters.AddWithValue("@name", script.FileName);
            record.Parameters.AddWithValue("@checksum", script.Checksum);
            record.Parameters.AddWithValue("@ms", (int)watch.ElapsedMilliseconds);
            await record.ExecuteNonQueryAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw new InvalidOperationException($"{script.Kind} {script.FileName} failed and was rolled back: {ex.Message}", ex);
        }
        LogApplied(logger, script.Kind, script.FileName, watch.ElapsedMilliseconds);
    }

    private async Task EnsureDatabaseExistsAsync(CancellationToken cancellationToken)
    {
        var builder = new SqlConnectionStringBuilder(connectionString);
        var database = builder.InitialCatalog;
        if (string.IsNullOrWhiteSpace(database))
        {
            throw new InvalidOperationException("ConnectionStrings:SmartLiving must name a database (Database=...).");
        }
        builder.InitialCatalog = "master";
        await using var connection = new SqlConnection(builder.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(
            "IF DB_ID(@db) IS NULL BEGIN DECLARE @sql NVARCHAR(400) = N'CREATE DATABASE ' + QUOTENAME(@db); EXEC (@sql); END;",
            connection);
        command.Parameters.AddWithValue("@db", database);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task<Dictionary<(string Kind, int Version), string>> LoadHistoryAsync(
        SqlConnection connection, CancellationToken cancellationToken)
    {
        var history = new Dictionary<(string, int), string>();
        await using var command = new SqlCommand("SELECT Kind, Version, Checksum FROM dbo.__SchemaHistory;", connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            history[(reader.GetString(0), reader.GetInt32(1))] = reader.GetString(2);
        }
        return history;
    }

    private static async Task ExecuteAsync(SqlConnection connection, SqlTransaction? transaction, string sql,
        CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand(sql, connection, transaction) { CommandTimeout = 300 };
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>Scripts are embedded from DB/migrations and DB/seeds (see SmartLiving.Infrastructure.csproj).</summary>
    internal static List<Script> LoadScripts(string kind)
    {
        var assembly = typeof(SqlMigrationRunner).Assembly;
        var prefix = ResourcePrefix + (kind == SeedKind ? "seeds." : "migrations.");
        var scripts = new List<Script>();
        foreach (var resource in assembly.GetManifestResourceNames().Where(n => n.StartsWith(prefix, StringComparison.Ordinal)))
        {
            var fileName = resource[prefix.Length..];
            var match = ScriptName().Match(fileName);
            if (!match.Success)
            {
                throw new InvalidOperationException($"{fileName} does not follow V{{n}}_{{Description}}.sql.");
            }
            var sql = Read(assembly, resource);
            scripts.Add(new Script(kind, int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture), fileName, sql, Checksum(sql)));
        }
        var duplicate = scripts.GroupBy(s => s.Version).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
        {
            throw new InvalidOperationException(
                $"Duplicate {kind} version V{duplicate.Key}: {string.Join(", ", duplicate.Select(s => s.FileName))}.");
        }
        return scripts.OrderBy(s => s.Version).ToList();
    }

    private static string Read(Assembly assembly, string resource)
    {
        using var stream = assembly.GetManifestResourceStream(resource)!;
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    /// <summary>Line endings are normalised so a Git checkout on Windows or Linux yields the same checksum.</summary>
    private static string Checksum(string sql) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sql.Replace("\r\n", "\n", StringComparison.Ordinal))));

    private const string CreateHistoryTableSql = """
        IF OBJECT_ID(N'dbo.__SchemaHistory', N'U') IS NULL
        CREATE TABLE dbo.__SchemaHistory (
            Kind NVARCHAR(10) NOT NULL,
            Version INT NOT NULL,
            ScriptName NVARCHAR(200) NOT NULL,
            Checksum CHAR(64) NOT NULL,
            AppliedAt DATETIME2 NOT NULL,
            ExecutionMs INT NOT NULL,
            CONSTRAINT PK___SchemaHistory PRIMARY KEY (Kind, Version)
        );
        """;

    [GeneratedRegex(@"^\s*GO\s*;?\s*$", RegexOptions.IgnoreCase | RegexOptions.Multiline)]
    private static partial Regex BatchSeparator();

    [GeneratedRegex(@"^V(\d+)_+[A-Za-z0-9_]+\.sql$")]
    private static partial Regex ScriptName();

    [LoggerMessage(Level = LogLevel.Information, Message = "Database is up to date ({Applied} script(s) applied, {Total} known).")]
    private static partial void LogUpToDate(ILogger logger, int applied, int total);

    [LoggerMessage(Level = LogLevel.Information, Message = "Applied {Kind} {Script} in {Elapsed} ms.")]
    private static partial void LogApplied(ILogger logger, string kind, string script, long elapsed);

    internal sealed record Script(string Kind, int Version, string FileName, string Sql, string Checksum);
}
