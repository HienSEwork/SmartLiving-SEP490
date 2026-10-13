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

        // Every {Name}Service in Features/ is exposed as I{Name}Service.
        foreach (var implementation in typeof(FeatureRegistration).Assembly.GetTypes()
                     .Where(t => t is { IsClass: true, IsAbstract: false }
                                 && t.Namespace?.StartsWith(FeaturesNamespace, StringComparison.Ordinal) == true
                                 && t.Name.EndsWith("Service", StringComparison.Ordinal)))
        {
            var contract = implementation.GetInterface($"I{implementation.Name}")
                ?? throw new InvalidOperationException($"{implementation.Name} must implement I{implementation.Name}.");
            services.AddScoped(contract, implementation);
        }
        return services;
    }
}
