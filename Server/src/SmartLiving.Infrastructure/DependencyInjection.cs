using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SmartLiving.Infrastructure.Ai;
using SmartLiving.Infrastructure.Email;
using SmartLiving.Infrastructure.Maps;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Persistence.Database;
using SmartLiving.Infrastructure.Push;
using SmartLiving.Infrastructure.Security;
using SmartLiving.Infrastructure.Storage;
using SmartLiving.Infrastructure.Zalo;

namespace SmartLiving.Infrastructure;

/// <summary>
/// Registers persistence, security and external integrations. The API calls only <see cref="AddInfrastructure"/>
/// and <see cref="InitializeInfrastructureAsync"/>.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);

        // Persistence
        var connectionString = configuration.GetConnectionString("SmartLiving")
            ?? throw new InvalidOperationException("ConnectionStrings:SmartLiving is required.");
        services.AddDbContext<SmartLivingDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));

        // Every {Name}Repository in Repositories/<Feature>/ is exposed as I{Name}Repository.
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

        // Security (FE-01)
        services.AddSingleton(configuration.GetSection(JwtOptions.Section).Get<JwtOptions>() ?? new JwtOptions());
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddSingleton<ITokenRevocationStore, DistributedCacheTokenRevocationStore>();

        // Redis when a connection string is configured (Docker/production); in-process cache otherwise.
        var redis = configuration.GetConnectionString("Redis");
        if (string.IsNullOrWhiteSpace(redis))
        {
            services.AddDistributedMemoryCache();
        }
        else
        {
            services.AddStackExchangeRedisCache(o => o.Configuration = redis);
        }

        // External integrations
        var email = configuration.GetSection(EmailOptions.Section).Get<EmailOptions>() ?? new EmailOptions();
        services.AddSingleton(email);
        if (string.Equals(email.Provider, "Smtp", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<IEmailSender, SmtpEmailSender>();
        }
        else
        {
            services.AddSingleton<IEmailSender, LogEmailSender>();
        }
        services.AddHttpClient<IAiDiagnosisClient, AiDiagnosisHttpClient>(client =>
        {
            client.BaseAddress = new Uri(configuration["Services:Ai"] ?? "http://localhost:8000");
            client.Timeout = TimeSpan.FromSeconds(30);
        });
        services.AddSingleton<IMapsClient, GoogleMapsClient>();
        services.AddSingleton<IAddressSearchClient, OpenStreetMapAddressSearchClient>();
        services.AddSingleton<IPushSender, NullPushSender>();
        // Urgent alerts to a Zalo bot; off until Zalo:BotToken and Zalo:ChatIds are set. No HTTP logs: the URL holds the token.
        services.AddSingleton(configuration.GetSection(ZaloOptions.Section).Get<ZaloOptions>() ?? new ZaloOptions());
        services.AddHttpClient<IZaloAlertSender, ZaloBotAlertSender>(client => client.Timeout = TimeSpan.FromSeconds(5))
            .RemoveAllLoggers();
        services.AddSingleton<IFileStorage>(new LocalFileStorage(configuration["Storage:RootPath"] ?? "storage"));
        return services;
    }

    /// <summary>Applies DB/migrations (and demo seeds when enabled) before the host starts serving requests.</summary>
    public static Task InitializeInfrastructureAsync(this IServiceProvider services, CancellationToken cancellationToken = default) =>
        DatabaseInitializer.InitializeAsync(services, cancellationToken);
}
