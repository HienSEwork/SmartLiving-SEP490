using SmartLiving.Api.Extensions;
using SmartLiving.Api.Middlewares;
using SmartLiving.BLL;

// Presentation layer. References the Business Logic Layer only; clients reach it through SmartLiving.Gateway.
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddSwaggerWithJwt();
builder.Services.AddJwtAuthentication(builder.Configuration, builder.Environment);
builder.Services.AddAuthRateLimiting();
builder.Services.AddGatewayIntegration(builder.Configuration);
builder.Services.AddBusinessLogicLayer(builder.Configuration);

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
app.UseAuthorization();
app.MapControllers();

await app.Services.InitializeBusinessLogicLayerAsync();

app.Run();

public partial class Program { }
