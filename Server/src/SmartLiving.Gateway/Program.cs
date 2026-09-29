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

builder.Services.AddCors(o => o.AddPolicy("clients", p => p
    .WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? ["http://localhost:5173"])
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
