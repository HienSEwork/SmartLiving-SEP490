using Yarp.ReverseProxy.Transforms;

// SmartLiving API Gateway: the single entry point for admin-web and the mobile app.
//   /api/**      -> Core API (SmartLiving.Api)
//   /swagger/**  -> Core API Swagger UI (Development)
//   /ai/**       -> AI System (/api/**)
// The Core API rejects any request that does not carry the gateway secret stamped here.
var builder = WebApplication.CreateBuilder(args);

var gatewaySecret = builder.Configuration["Gateway:SharedSecret"];
if (string.IsNullOrWhiteSpace(gatewaySecret))
{
    throw new InvalidOperationException("Gateway:SharedSecret is required (same value as the Core API).");
}

var allowedOrigins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? ["http://localhost:5173"];
var isDevelopment = builder.Environment.IsDevelopment();
builder.Services.AddCors(o => o.AddPolicy("clients", p => p
    // Development: any http://localhost:<port> (Vite moves to 5174, 5175… when 5173 is busy).
    .SetIsOriginAllowed(origin => allowedOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase)
                                  || (isDevelopment && Uri.TryCreate(origin, UriKind.Absolute, out var uri) && uri.IsLoopback))
    .AllowAnyHeader()
    .AllowAnyMethod()));

builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddTransforms(context =>
    {
        // Overwrites any value a client might send, so only the gateway can present the secret.
        context.AddRequestHeader("X-Gateway-Secret", gatewaySecret, append: false);
    });

var app = builder.Build();
app.UseCors("clients");
app.MapGet("/health", () => Results.Ok(new { service = "smartliving-gateway", status = "UP" }));
app.MapReverseProxy().RequireCors("clients");
app.Run();
