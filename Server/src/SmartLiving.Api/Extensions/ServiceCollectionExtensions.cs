using System.IdentityModel.Tokens.Jwt;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using SmartLiving.Api.Common;
using SmartLiving.Api.Common.Localization;
using SmartLiving.Api.Middlewares;
using SmartLiving.Infrastructure.Security;

namespace SmartLiving.Api.Extensions;

public static class RateLimitPolicies
{
    /// <summary>Endpoints that take a password, an OTP or send an email (Auth:RequestsPerMinutePerIp, default 20).</summary>
    public const string Auth = "auth";

    /// <summary>Session upkeep called by signed-in clients: refresh, logout, me (Auth:SessionRequestsPerMinutePerIp, default 120).</summary>
    public const string AuthSession = "auth-session";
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
        EnsureProductionSecurity(configuration, environment, jwt);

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
                    RequireSignedTokens = true,
                    RequireExpirationTime = true,
                    ValidAlgorithms = [JwtOptions.Algorithm],     // no "none", no algorithm switching
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = jwt.SigningKey(),
                    NameClaimType = "name",
                    RoleClaimType = "role",
                    ClockSkew = TimeSpan.FromSeconds(30)
                };
                o.Events = new JwtBearerEvents
                {
                    // Revoked access tokens are rejected before they expire: the token itself (logout) or every token
                    // of its user issued before a sign-out-everywhere (password change/reset, lock, role change, theft).
                    OnTokenValidated = async context =>
                    {
                        var principal = context.Principal;
                        var tokenId = principal?.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
                        var userId = principal?.GetUserId() ?? Guid.Empty;
                        var issuedAt = long.TryParse(principal?.FindFirst(JwtRegisteredClaimNames.Iat)?.Value, out var iat)
                            ? DateTimeOffset.FromUnixTimeSeconds(iat).UtcDateTime
                            : DateTime.MinValue;    // a token without iat counts as issued before any revocation
                        var revoked = context.HttpContext.RequestServices.GetRequiredService<ITokenRevocationStore>();
                        if (tokenId is null || userId == Guid.Empty
                            || await revoked.IsRevokedAsync(tokenId, userId, issuedAt, context.HttpContext.RequestAborted))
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
                        await context.Response.WriteAsJsonAsync(ErrorResponse.From("UNAUTHORIZED", MessageLocalizer.Localize(message, context.HttpContext)!));
                    },
                    OnForbidden = context =>
                    {
                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        return context.Response.WriteAsJsonAsync(
                            ErrorResponse.From("MSG10", MessageLocalizer.Localize("Bạn không có quyền thực hiện thao tác này.", context.HttpContext)!));
                    },
                };
            });
        // Secure by default (BR-04): an endpoint without [Authorize] or [AllowAnonymous] still requires a signed-in user.
        services.AddAuthorization(o => o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
        return services;
    }

    /// <summary>
    /// Outside Development and Testing the API refuses to start with a development secret: a guessable JWT key lets anyone
    /// mint tokens, a known gateway secret lets clients bypass the gateway, and the Log email provider writes OTPs to logs.
    /// </summary>
    private static void EnsureProductionSecurity(IConfiguration configuration, IHostEnvironment environment, JwtOptions jwt)
    {
        if (environment.IsDevelopment() || environment.IsEnvironment("Testing"))
        {
            return;
        }
        if (!jwt.HasProductionKey)
        {
            throw new InvalidOperationException(
                $"Jwt:Key must be set to a secret of at least {JwtOptions.MinimumKeyBytes} bytes outside Development.");
        }
        var gateway = configuration.GetSection(GatewayOptions.Section).Get<GatewayOptions>() ?? new GatewayOptions();
        if (!gateway.RequireGateway || !gateway.HasProductionSecret)
        {
            throw new InvalidOperationException(
                $"Gateway:RequireGateway must be true and Gateway:SharedSecret a secret of at least {GatewayOptions.MinimumSecretBytes} bytes outside Development.");
        }
        if (string.Equals(configuration["Email:Provider"] ?? "Log", "Log", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Email:Provider must be Smtp outside Development (Log writes OTP codes to the log).");
        }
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
                    ErrorResponse.From("TOO_MANY_REQUESTS", MessageLocalizer.Localize(
                        "Bạn thử quá nhiều lần. Vui lòng đợi một phút rồi thử lại.", context.HttpContext)!), cancellationToken));
            };
            o.AddPolicy(RateLimitPolicies.Auth, http => PerIpPerMinute(http, RateLimitPolicies.Auth, "Auth:RequestsPerMinutePerIp", 20));
            o.AddPolicy(RateLimitPolicies.AuthSession, http =>
                PerIpPerMinute(http, RateLimitPolicies.AuthSession, "Auth:SessionRequestsPerMinutePerIp", 120));
        });
        return services;
    }

    private static RateLimitPartition<string> PerIpPerMinute(HttpContext http, string policy, string setting, int defaultLimit) =>
        RateLimitPartition.GetFixedWindowLimiter(
            $"{policy}:{http.Connection.RemoteIpAddress?.ToString() ?? "unknown"}",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = http.RequestServices.GetRequiredService<IConfiguration>().GetValue(setting, defaultLimit),
                Window = TimeSpan.FromMinutes(1)
            });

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
