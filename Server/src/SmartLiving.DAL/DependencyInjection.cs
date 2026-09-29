using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SmartLiving.DAL.Context;
using SmartLiving.DAL.Database;
using SmartLiving.DAL.Repositories.Implementations;
using SmartLiving.DAL.Repositories.Interfaces;

namespace SmartLiving.DAL;

/// <summary>Registers the Data Access Layer. Called only by the Business Logic Layer.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddDataAccessLayer(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("SmartLiving")
            ?? throw new InvalidOperationException("ConnectionStrings:SmartLiving is required.");
        services.AddDbContext<SmartLivingDbContext>(options => options.UseSqlServer(connectionString));

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));

        // Every I{Name}Repository in Repositories/Interfaces is served by {Name}Repository in Repositories/Implementations.
        var implementations = typeof(GenericRepository<>).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && t.Name.EndsWith("Repository", StringComparison.Ordinal));
        foreach (var implementation in implementations)
        {
            var contract = implementation.GetInterface($"I{implementation.Name}");
            if (contract is not null)
            {
                services.AddScoped(contract, implementation);
            }
        }
        return services;
    }

    /// <summary>Applies DB/migrations (and demo seeds when enabled) before the host starts serving requests.</summary>
    public static Task InitializeDataAccessLayerAsync(this IServiceProvider services, CancellationToken cancellationToken = default) =>
        DatabaseInitializer.InitializeAsync(services, cancellationToken);
}
