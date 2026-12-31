using SmartLiving.Api.Extensions;
using SmartLiving.Api.Middlewares;
using SmartLiving.Infrastructure;

// Core API host: feature slices + infrastructure. Clients reach it only through SmartLiving.Gateway.
var builder = WebApplication.CreateBuilder(args);

// Response messages follow Accept-Language (Vietnamese by default, English on request).
builder.Services.AddControllers(o => o.Filters.Add<SmartLiving.Api.Common.Localization.LocalizeMessageFilter>());
builder.Services.AddSwaggerWithJwt();
builder.Services.AddJwtAuthentication(builder.Configuration, builder.Environment);
builder.Services.AddAuthRateLimiting();
builder.Services.AddGatewayIntegration(builder.Configuration);
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddFeatures(builder.Configuration);

var app = builder.Build();

app.UseForwardedHeaders();
app.UseMiddleware<GatewayOnlyMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseRateLimiter();
app.UseAuthentication();
app.UseMiddleware<TemporaryPasswordMiddleware>();
app.UseAuthorization();
app.MapControllers();

await app.Services.InitializeInfrastructureAsync();

app.Run();

public partial class Program { }
