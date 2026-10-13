using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using SmartLiving.Tests.Auth;
using Swashbuckle.AspNetCore.Swagger;
using Xunit;

namespace SmartLiving.Tests.Architecture;

/// <summary>The OpenAPI document must build: no two endpoints on the same method and path, no ambiguous schema names.</summary>
public sealed class OpenApiTests(AuthApiFactory factory) : IClassFixture<AuthApiFactory>
{
    [Fact]
    public void OpenApiDocumentCoversEveryEndpoint()
    {
        var document = factory.Services.GetRequiredService<ISwaggerProvider>().GetSwagger("v1");
        var actions = factory.Services.GetRequiredService<IActionDescriptorCollectionProvider>().ActionDescriptors.Items;

        var operations = document.Paths.Sum(p => p.Value.Operations.Count);
        Assert.Equal(actions.Count, operations);
        Assert.NotEmpty(document.Components.Schemas);
    }
}
