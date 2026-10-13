using SmartLiving.Api.Features.Auth;

namespace SmartLiving.Api.Extensions;

/// <summary>Registers every feature slice under <c>Features/</c>: AutoMapper profiles, handlers and feature options.</summary>
public static class FeatureRegistration
{
    private const string FeaturesNamespace = "SmartLiving.Api.Features";

    public static IServiceCollection AddFeatures(this IServiceCollection services, IConfiguration configuration)
    {
        // AutoMapper >= 15 reads a (free Community) license key; without one it only logs a warning.
        var autoMapperLicense = configuration["AutoMapper:LicenseKey"];
        services.AddAutoMapper(cfg =>
        {
            if (!string.IsNullOrWhiteSpace(autoMapperLicense))
            {
                cfg.LicenseKey = autoMapperLicense;
            }
        }, typeof(FeatureRegistration).Assembly);

        services.AddSingleton(configuration.GetSection(AuthOptions.Section).Get<AuthOptions>() ?? new AuthOptions());

        // Every use-case handler ({UseCase}Handler) is injected into its endpoint by its concrete type;
        // feature services shared by several use cases ({Name}Service) are exposed as I{Name}Service.
        foreach (var type in typeof(FeatureRegistration).Assembly.GetTypes()
                     .Where(t => t is { IsClass: true, IsAbstract: false, IsNested: false }
                                 && t.Namespace?.StartsWith(FeaturesNamespace, StringComparison.Ordinal) == true))
        {
            if (type.Name.EndsWith("Handler", StringComparison.Ordinal))
            {
                services.AddScoped(type);
            }
            else if (type.Name.EndsWith("Service", StringComparison.Ordinal))
            {
                var contract = type.GetInterface($"I{type.Name}")
                    ?? throw new InvalidOperationException($"{type.Name} must implement I{type.Name}.");
                services.AddScoped(contract, type);
            }
        }
        return services;
    }
}
