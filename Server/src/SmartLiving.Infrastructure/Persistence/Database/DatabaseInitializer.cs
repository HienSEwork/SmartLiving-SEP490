using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure;
using SmartLiving.Infrastructure.Persistence;

namespace SmartLiving.Infrastructure.Persistence.Database;

public static class DatabaseInitializer
{
    /// <summary>DEMO ONLY password of every account in DB/seeds. Never use in production.</summary>
    public const string DemoPassword = "Demo@123";

    /// <summary>PBKDF2-SHA512 hash of <see cref="DemoPassword"/>; the same value is used in DB/seeds/V1_Demo_Accounts.sql.</summary>
    public const string DemoPasswordHash =
        "PBKDF2-SHA512$210000$VUFs2byQolQ7bI62Cgy6Pg==$kmu0azwOjXHb3Sb6MClwCYbU3S1J+c4wtmGeePFTe9A=";

    /// <summary>
    /// SQL Server: applies DB/migrations (and DB/seeds when <c>Database:SeedDemoData</c> is true).
    /// Other providers (the SQLite test host): builds the schema from the EF model and adds the demo logins.
    /// </summary>
    public static async Task InitializeAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var provider = scope.ServiceProvider;
        var db = provider.GetRequiredService<SmartLivingDbContext>();
        var configuration = provider.GetRequiredService<IConfiguration>();

        if (db.Database.IsSqlServer())
        {
            if (!configuration.GetValue("Database:ApplyMigrationsOnStartup", true))
            {
                return;
            }
            var logger = provider.GetRequiredService<ILogger<SqlMigrationRunner>>();
            var runner = new SqlMigrationRunner(db.Database.GetConnectionString()!, logger);
            var seed = configuration.GetValue("Database:SeedDemoData", false);
            await runner.RunAsync(seed, cancellationToken);
            if (seed)
            {
                await SeedDemoFilesAsync(configuration["Storage:RootPath"] ?? "storage", cancellationToken);
            }
            return;
        }

        await db.Database.EnsureCreatedAsync(cancellationToken);
        await SeedDemoUsersAsync(db, cancellationToken);
    }

    private const string SeedFilePrefix = "SmartLiving.Db.seedfiles/";

    /// <summary>
    /// Copies the files that the demo seed rows point to (DB/seeds/files, each marked "DỮ LIỆU DEMO") into the file
    /// storage, so receipts, photos and documents of a fresh demo database can be opened. Existing files are kept.
    /// </summary>
    internal static async Task SeedDemoFilesAsync(string rootPath, CancellationToken cancellationToken)
    {
        var assembly = typeof(DatabaseInitializer).Assembly;
        foreach (var name in assembly.GetManifestResourceNames().Where(n => n.StartsWith(SeedFilePrefix, StringComparison.Ordinal)))
        {
            var path = Path.Combine(rootPath, name[SeedFilePrefix.Length..].Replace('\\', '/'));
            if (File.Exists(path))
            {
                continue;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await using var source = assembly.GetManifestResourceStream(name)!;
            await using var target = File.Create(path);
            await source.CopyToAsync(target, cancellationToken);
        }
    }

    private static async Task SeedDemoUsersAsync(SmartLivingDbContext db, CancellationToken cancellationToken)
    {
        (Guid Id, string Email, string Name, string Role)[] users =
        [
            (DemoIds.Admin, "admin@smartliving.local", "Demo Administrator", UserRoles.Admin),
            (DemoIds.Owner, "demo@smartliving.local", "Demo Owner", UserRoles.Owner),
            (DemoIds.Resident, "resident@smartliving.local", "Demo Resident", UserRoles.Resident),
            (DemoIds.Technician, "technician@smartliving.local", "Demo Technician", UserRoles.Technician),
            (DemoIds.Provider, "provider@smartliving.local", "Demo Provider", UserRoles.Provider),
        ];
        var now = DateTime.UtcNow;
        foreach (var (id, email, name, role) in users)
        {
            if (!await db.Users.AnyAsync(u => u.Email == email, cancellationToken))
            {
                db.Users.Add(new User(id, email, name, null, role, DemoPasswordHash, UserStatus.Active, now));
            }
        }
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>User ids shared with DB/seeds/V1_Demo_Accounts.sql.</summary>
    public static class DemoIds
    {
        public static readonly Guid Admin = Guid.Parse("20000000-0000-0000-0000-000000000001");
        public static readonly Guid Owner = Guid.Parse("20000000-0000-0000-0000-000000000002");
        public static readonly Guid Resident = Guid.Parse("20000000-0000-0000-0000-000000000003");
        public static readonly Guid Technician = Guid.Parse("20000000-0000-0000-0000-000000000004");
        public static readonly Guid Provider = Guid.Parse("20000000-0000-0000-0000-000000000005");
    }
}
