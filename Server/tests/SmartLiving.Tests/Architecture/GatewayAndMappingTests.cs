using System.Net;
using AutoMapper;
using Microsoft.Extensions.DependencyInjection;
using SmartLiving.Api.Extensions;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure;
using SmartLiving.Tests.Auth;
using Xunit;

namespace SmartLiving.Tests.Architecture;

public sealed class GatewayAndMappingTests(AuthApiFactory factory) : IClassFixture<AuthApiFactory>
{
    [Fact]
    public async Task RequestNotForwardedByGatewayIsRejected()
    {
        using var direct = factory.Server.CreateClient();     // no X-Gateway-Secret header

        var response = await direct.GetAsync(new Uri("/api/v1/minihouses", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains("GATEWAY_REQUIRED", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task RequestWithWrongGatewaySecretIsRejected()
    {
        using var direct = factory.Server.CreateClient();
        direct.DefaultRequestHeaders.Add("X-Gateway-Secret", "guess");

        var response = await direct.GetAsync(new Uri("/api/v1/minihouses", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task HealthProbeDoesNotNeedTheGateway()
    {
        using var direct = factory.Server.CreateClient();

        var response = await direct.GetAsync(new Uri("/health", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task RequestThroughGatewayIsServed()
    {
        using var client = factory.CreateClient();             // carries the gateway secret

        var response = await client.GetAsync(new Uri("/api/v1/minihouses", UriKind.Relative));

        // Past the gateway check, the API itself asks the anonymous caller to sign in.
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public void AutoMapperProfilesAreValid()
    {
        using var scope = factory.Services.CreateScope();
        var mapper = scope.ServiceProvider.GetRequiredService<IMapper>();

        mapper.ConfigurationProvider.AssertConfigurationIsValid();
    }
}
