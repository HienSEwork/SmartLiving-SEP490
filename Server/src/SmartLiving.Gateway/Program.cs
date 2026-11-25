using System.Text;
using Yarp.ReverseProxy.Transforms;

// SmartLiving API Gateway: the single entry point for admin-web and the mobile app.
//   /api/**      -> Core API (SmartLiving.Api)
//   /swagger/**  -> Core API Swagger UI (Development)
//   /ai/**       -> AI System (/api/**)
// The Core API rejects any request that does not carry the gateway secret stamped here.
var builder = WebApplication.CreateBuilder(args);

const string DevelopmentSecret = "SmartLiving-dev-gateway-secret-change-me";
var isDevelopment = builder.Environment.IsDevelopment();
var gatewaySecret = builder.Configuration["Gateway:SharedSecret"];
if (string.IsNullOrWhiteSpace(gatewaySecret))
{
    throw new InvalidOperationException("Gateway:SharedSecret is required (same value as the Core API).");
}
if (!isDevelopment && (gatewaySecret == DevelopmentSecret || Encoding.UTF8.GetByteCount(gatewaySecret) < 32))
{
    throw new InvalidOperationException("Gateway:SharedSecret must be a secret of at least 32 bytes outside Development.");
}

var allowedOrigins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? ["http://localhost:5173"];
builder.Services.AddCors(o => o.AddPolicy("clients", p => p
    // Development: any http://localhost:<port> (Vite moves to 5174, 5175… when 5173 is busy).
    // Production: only the listed origins, never a wildcard, because credentials (the refresh-token cookie) are allowed.
    .SetIsOriginAllowed(origin => allowedOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase)
                                  || (isDevelopment && Uri.TryCreate(origin, UriKind.Absolute, out var uri) && uri.IsLoopback))
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()));

builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddTransforms(context =>
    {
        // Overwrites any value a client might send, so only the gateway can present the secret.
        context.AddRequestHeader("X-Gateway-Secret", gatewaySecret, append: false);
    });

var app = builder.Build();

// Baseline browser hardening for every response (the API only serves JSON and files).
app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers.XContentTypeOptions = "nosniff";
    headers.XFrameOptions = "DENY";
    headers["Referrer-Policy"] = "no-referrer";
    if (context.Request.IsHttps)
    {
        headers.StrictTransportSecurity = "max-age=31536000; includeSubDomains";
    }
    await next();
});
app.UseCors("clients");
app.MapGet("/health", () => Results.Ok(new { service = "smartliving-gateway", status = "UP" }));
app.MapReverseProxy().RequireCors("clients");
app.Run();
