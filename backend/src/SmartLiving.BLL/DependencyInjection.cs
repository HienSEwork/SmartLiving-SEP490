using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SmartLiving.BLL.Integrations.Ai;
using SmartLiving.BLL.Integrations.Email;
using SmartLiving.BLL.Integrations.Maps;
using SmartLiving.BLL.Integrations.Push;
using SmartLiving.BLL.Integrations.Storage;
using SmartLiving.BLL.Options;
using SmartLiving.BLL.Security;
using SmartLiving.BLL.Services.Implementations;
using SmartLiving.DAL;

namespace SmartLiving.BLL;

/// <summary>
/// Registers the Business Logic Layer (and, through it, the Data Access Layer).
/// The API layer calls only <see cref="AddBusinessLogicLayer"/> and <see cref="InitializeBusinessLogicLayerAsync"/>.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddBusinessLogicLayer(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDataAccessLayer(configuration);

        // Profiles in Mappings/. AutoMapper >= 15 reads a (free Community) license key; without one it only logs a warning.
        var autoMapperLicense = configuration["AutoMapper:LicenseKey"];
        services.AddAutoMapper(cfg =>
        {
            if (!string.IsNullOrWhiteSpace(autoMapperLicense))
            {
                cfg.LicenseKey = autoMapperLicense;
            }
        }, typeof(DependencyInjection).Assembly);
        services.TryAddSingleton(TimeProvider.System);

        // Every {Name}Service in Services/Implementations is exposed as I{Name}Service.
        foreach (var implementation in typeof(AuthService).Assembly.GetTypes()
                     .Where(t => t is { IsClass: true, IsAbstract: false }
                                 && t.Namespace == typeof(AuthService).Namespace
                                 && t.Name.EndsWith("Service", StringComparison.Ordinal)))
        {
            var contract = implementation.GetInterface($"I{implementation.Name}")
                ?? throw new InvalidOperationException($"{implementation.Name} must implement I{implementation.Name}.");
            services.AddScoped(contract, implementation);
        }

        // Security (FE-01)
        services.AddSingleton(configuration.GetSection(JwtOptions.Section).Get<JwtOptions>() ?? new JwtOptions());
        services.AddSingleton(configuration.GetSection(AuthOptions.Section).Get<AuthOptions>() ?? new AuthOptions());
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
        services.AddSingleton<IPushSender, NullPushSender>();
        services.AddSingleton<IFileStorage>(new LocalFileStorage(configuration["Storage:RootPath"] ?? "storage"));
        return services;
    }

    /// <summary>Prepares the database (versioned migrations and, in Development, demo seeds).</summary>
    public static Task InitializeBusinessLogicLayerAsync(this IServiceProvider services, CancellationToken cancellationToken = default) =>
        services.InitializeDataAccessLayerAsync(cancellationToken);
}
