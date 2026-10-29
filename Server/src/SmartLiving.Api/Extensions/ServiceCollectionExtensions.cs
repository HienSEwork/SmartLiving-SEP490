using System.IdentityModel.Tokens.Jwt;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using SmartLiving.Api.Common;
using SmartLiving.Api.Middlewares;
using SmartLiving.Infrastructure.Security;

namespace SmartLiving.Api.Extensions;

public static class RateLimitPolicies
{
    public const string Auth = "auth";
}

/// <summary>Presentation-layer setup: Swagger, JWT bearer, rate limiting, gateway enforcement.</summary>
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddSwaggerWithJwt(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(o =>
        {
            o.SwaggerDoc("v1", new OpenApiInfo { Title = "SmartLiving Core API", Version = "v1" });
            o.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header
            });
            o.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
                    Array.Empty<string>()
                }
            });
            o.SchemaFilter<SwaggerSeedDataSchemaFilter>();
        });
        return services;
    }

    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        var jwt = configuration.GetSection(JwtOptions.Section).Get<JwtOptions>() ?? new JwtOptions();
        if (!environment.IsDevelopment() && !environment.IsEnvironment("Testing")
            && (jwt.Key == JwtOptions.DevelopmentKey || jwt.Key.Length < 32))
        {
            throw new InvalidOperationException("Jwt:Key must be set to a secret of at least 32 characters outside Development.");
        }

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(o =>
            {
                o.MapInboundClaims = false;     // keep sub / jti / role claim names as issued
                o.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = jwt.SigningKey(),
                    NameClaimType = "name",
                    RoleClaimType = "role",
                    ClockSkew = TimeSpan.FromSeconds(30)
                };
                o.Events = new JwtBearerEvents
                {
                    // Access tokens revoked by logout / password change are rejected before they expire.
                    OnTokenValidated = async context =>
                    {
                        var tokenId = context.Principal?.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
                        var revoked = context.HttpContext.RequestServices.GetRequiredService<ITokenRevocationStore>();
                        if (tokenId is null || await revoked.IsRevokedAsync(tokenId, context.HttpContext.RequestAborted))
                        {
                            context.Fail("Phiên đăng nhập đã bị thu hồi.");
                        }
                    },
                    // Same error body as every other failure, so clients can show a message and redirect to login.
                    OnChallenge = async context =>
                    {
                        context.HandleResponse();
                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        context.Response.Headers.WWWAuthenticate = "Bearer";
                        var message = context.AuthenticateFailure is null
                            ? "Vui lòng đăng nhập để tiếp tục."
                            : "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.";
                        await context.Response.WriteAsJsonAsync(ErrorResponse.From("UNAUTHORIZED", message));
                    },
                    OnForbidden = context =>
                    {
                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        return context.Response.WriteAsJsonAsync(
                            ErrorResponse.From("MSG10", "Bạn không có quyền thực hiện thao tác này."));
                    },
                };
            });
        services.AddAuthorization();
        return services;
    }

    public static IServiceCollection AddAuthRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.OnRejected = (context, cancellationToken) =>
            {
                context.HttpContext.Response.Headers.RetryAfter = "60";
                return new ValueTask(context.HttpContext.Response.WriteAsJsonAsync(
                    ErrorResponse.From("TOO_MANY_REQUESTS", "Bạn thử quá nhiều lần. Vui lòng đợi một phút rồi thử lại."), cancellationToken));
            };
            o.AddPolicy(RateLimitPolicies.Auth, http => RateLimitPartition.GetFixedWindowLimiter(
                http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = http.RequestServices.GetRequiredService<IConfiguration>().GetValue("Auth:RequestsPerMinutePerIp", 20),
                    Window = TimeSpan.FromMinutes(1)
                }));
        });
        return services;
    }

    /// <summary>
    /// Only the gateway can reach the API, so its X-Forwarded-For / X-Forwarded-Proto are trusted: rate limiting and
    /// logs then see the real client address instead of the gateway's.
    /// </summary>
    public static IServiceCollection AddGatewayIntegration(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(configuration.GetSection(GatewayOptions.Section).Get<GatewayOptions>() ?? new GatewayOptions());
        services.Configure<ForwardedHeadersOptions>(o =>
        {
            o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            o.KnownNetworks.Clear();
            o.KnownProxies.Clear();
        });
        return services;
    }
}
