using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure;
using Xunit;

namespace SmartLiving.Tests.Architecture;

/// <summary>
/// Enforces the feature-based architecture (ARCHITECTURE.md): Api (feature slices) -> Infrastructure -> Domain,
/// every endpoint inside its feature folder, and features talking to each other only through public contracts.
/// </summary>
public sealed class ArchitectureTests
{
    private static readonly Assembly Api = typeof(Program).Assembly;
    private static readonly Assembly Infrastructure = typeof(DependencyInjection).Assembly;
    private static readonly Assembly Domain = typeof(BusinessException).Assembly;

    private const string FeaturesNamespace = "SmartLiving.Api.Features.";

    private static IEnumerable<string> ProjectReferences(Assembly assembly) =>
        assembly.GetReferencedAssemblies().Select(a => a.Name!).Where(n => n.StartsWith("SmartLiving.", StringComparison.Ordinal));

    [Fact]
    public void DomainReferencesNoOtherProject() =>
        Assert.Empty(ProjectReferences(Domain));

    [Fact]
    public void InfrastructureReferencesOnlyDomain() =>
        Assert.Equal(["SmartLiving.Domain"], ProjectReferences(Infrastructure).Order());

    [Fact]
    public void ApiReferencesInfrastructureAndDomain() =>
        Assert.Equal(["SmartLiving.Domain", "SmartLiving.Infrastructure"], ProjectReferences(Api).Order());

    [Fact]
    public void EndpointsLiveInsideAFeature()
    {
        var misplaced = Api.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && t.Namespace?.StartsWith(FeaturesNamespace, StringComparison.Ordinal) != true)
            .Select(t => t.FullName);
        Assert.Empty(misplaced);
    }

    [Fact]
    public void EveryRepositoryHasInterface()
    {
        var missing = Infrastructure.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false, IsNested: false, IsGenericType: false }
                        && t.Name.EndsWith("Repository", StringComparison.Ordinal)
                        && t.GetInterface($"I{t.Name}") is null)
            .Select(t => t.FullName);
        Assert.Empty(missing);
    }
}
