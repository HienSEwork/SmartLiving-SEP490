using System.Security.Cryptography;
using System.Text;
using SmartLiving.BLL.DTOs.Common;

namespace SmartLiving.Api.Middlewares;

/// <summary>Configuration section <c>Gateway</c>.</summary>
public sealed class GatewayOptions
{
    public const string Section = "Gateway";
    public const string HeaderName = "X-Gateway-Secret";

    /// <summary>When true (default) only requests forwarded by SmartLiving.Gateway are served.</summary>
    public bool RequireGateway { get; init; } = true;

    /// <summary>Shared with the gateway, which stamps it on every request it forwards.</summary>
    public string SharedSecret { get; init; } = string.Empty;
}

/// <summary>
/// Clients (admin-web, mobile) must go through the API Gateway: a request without the gateway's shared secret is
/// rejected with 403. <c>/health</c> stays open for container probes.
/// </summary>
public sealed class GatewayOnlyMiddleware(RequestDelegate next, GatewayOptions options)
{
    private readonly byte[] _secret = Encoding.UTF8.GetBytes(options.SharedSecret);

    public async Task InvokeAsync(HttpContext context)
    {
        if (!options.RequireGateway || context.Request.Path.StartsWithSegments("/health") || IsFromGateway(context.Request))
        {
            await next(context);
            return;
        }
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        await context.Response.WriteAsJsonAsync(ErrorResponse.From("GATEWAY_REQUIRED",
            "Call the SmartLiving API through the API Gateway."));
    }

    private bool IsFromGateway(HttpRequest request)
    {
        var presented = Encoding.UTF8.GetBytes(request.Headers[GatewayOptions.HeaderName].ToString());
        return _secret.Length > 0 && CryptographicOperations.FixedTimeEquals(presented, _secret);
    }
}
