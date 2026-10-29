using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Tests.Maintenance;

namespace SmartLiving.Tests.Occupancies;

/// <summary>
/// Core API on an in-memory SQLite database. Occupancies carry a SQL Server <c>rowversion</c>, so the model is
/// customised the same way as for the maintenance tests.
/// </summary>
public sealed class OccupancyApiFactory : WebApplicationFactory<Program>
{
    public const string GatewaySecret = "test-gateway-secret";

    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    protected override void ConfigureClient(HttpClient client)
    {
        base.ConfigureClient(client);
        client.DefaultRequestHeaders.Add("X-Gateway-Secret", GatewaySecret);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection.Open();
        builder.UseEnvironment("Testing");
        builder.UseSetting("Auth:RequestsPerMinutePerIp", "100000");
        builder.UseSetting("Gateway:RequireGateway", "true");
        builder.UseSetting("Gateway:SharedSecret", GatewaySecret);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<SmartLivingDbContext>>();
            services.AddDbContext<SmartLivingDbContext>(o => o.UseSqlite(_connection)
                .ReplaceService<IModelCustomizer, SqliteRowVersionModelCustomizer>());
            services.RemoveAll<IDistributedCache>();
            services.AddDistributedMemoryCache();
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection.Dispose();
        }
    }
}
