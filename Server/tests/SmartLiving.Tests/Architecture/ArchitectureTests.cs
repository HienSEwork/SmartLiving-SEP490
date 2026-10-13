using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.Domain.Exceptions;
using SmartLiving.Infrastructure;
using Xunit;

namespace SmartLiving.Tests.Architecture;

/// <summary>
/// Enforces the feature-based (vertical slice) architecture described in ARCHITECTURE.md:
/// Api -> Infrastructure -> Domain, one endpoint + handler per use case inside its feature folder,
/// and features talking to each other only through declared public contracts.
/// </summary>
public sealed partial class ArchitectureTests
{
    private static readonly Assembly Api = typeof(Program).Assembly;
    private static readonly Assembly Infrastructure = typeof(DependencyInjection).Assembly;
    private static readonly Assembly Domain = typeof(BusinessException).Assembly;

    private const string FeaturesNamespace = "SmartLiving.Api.Features.";

    /// <summary>Types other features may use. Add a contract here only after the owning team agrees to it.</summary>
    private static readonly HashSet<string> PublicContracts = ["SmartLiving.Api.Features.Notifications.INotificationService"];

    private static IEnumerable<string> ProjectReferences(Assembly assembly) =>
        assembly.GetReferencedAssemblies().Select(a => a.Name!).Where(n => n.StartsWith("SmartLiving.", StringComparison.Ordinal));

    private static IEnumerable<Type> FeatureTypes() =>
        Api.GetTypes().Where(t => t.Namespace?.StartsWith(FeaturesNamespace, StringComparison.Ordinal) == true
                                  && !t.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), false));

    private static string FeatureOf(Type type) => type.Namespace![FeaturesNamespace.Length..].Split('.')[0];

    private static IEnumerable<Type> Endpoints() =>
        Api.GetTypes().Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract);

    // ------------------------------------------------------------------ project dependencies
    [Fact]
    public void DomainReferencesNoOtherProject() =>
        Assert.Empty(ProjectReferences(Domain));

    [Fact]
    public void InfrastructureReferencesOnlyDomain() =>
        Assert.Equal(["SmartLiving.Domain"], ProjectReferences(Infrastructure).Order());

    [Fact]
    public void ApiReferencesInfrastructureAndDomain() =>
        Assert.Equal(["SmartLiving.Domain", "SmartLiving.Infrastructure"], ProjectReferences(Api).Order());

    // ------------------------------------------------------------------ slices
    [Fact]
    public void EveryEndpointIsAUseCaseOfAFeature()
    {
        var misplaced = Endpoints()
            .Where(t => t.Namespace?.StartsWith(FeaturesNamespace, StringComparison.Ordinal) != true
                        || !t.Name.EndsWith("Endpoint", StringComparison.Ordinal)
                        || t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length != 1)
            .Select(t => t.FullName);
        Assert.Empty(misplaced);
    }

    [Fact]
    public void EndpointsDependOnlyOnTheirFeature()
    {
        var violations =
            from endpoint in Endpoints()
            from parameter in endpoint.GetConstructors().SelectMany(c => c.GetParameters())
            let dependency = parameter.ParameterType
            where dependency.Namespace?.StartsWith(FeaturesNamespace, StringComparison.Ordinal) != true
                  || FeatureOf(dependency) != FeatureOf(endpoint)
                  || !(dependency.Name.EndsWith("Handler", StringComparison.Ordinal) || dependency.Name.EndsWith("Service", StringComparison.Ordinal))
            select $"{endpoint.Name} -> {dependency.FullName}";
        Assert.Empty(violations);
    }

    [Fact]
    public void EveryHandlerHasOneHandleAsyncMethod()
    {
        var invalid = FeatureTypes()
            .Where(t => t.Name.EndsWith("Handler", StringComparison.Ordinal) && t.IsClass)
            .Where(t => !t.IsSealed || t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Count(m => m.Name == "HandleAsync") != 1)
            .Select(t => t.FullName);
        Assert.Empty(invalid);
    }

    [Fact]
    public void FeaturesUseOtherFeaturesOnlyThroughPublicContracts()
    {
        var featureNames = FeatureTypes().Select(FeatureOf).ToHashSet();
        var violations =
            from type in FeatureTypes()
            from used in SignatureTypes(type)
            where used.Namespace?.StartsWith(FeaturesNamespace, StringComparison.Ordinal) == true
                  && FeatureOf(used) != FeatureOf(type)
                  && !PublicContracts.Contains(used.FullName!)
            select $"{type.FullName} -> {used.FullName}";
        Assert.Empty(violations.Distinct());

        // Method bodies are not visible through reflection: check the source imports as well.
        var sourceViolations =
            from file in Directory.EnumerateFiles(FeaturesSourceDirectory(), "*.cs", SearchOption.AllDirectories)
            let own = Path.GetRelativePath(FeaturesSourceDirectory(), file).Split(Path.DirectorySeparatorChar)[0]
            from Match import in FeatureImport().Matches(File.ReadAllText(file))
            let other = import.Groups[1].Value
            where other != own && featureNames.Contains(other)
                  && !PublicContracts.Any(c => c.StartsWith($"{FeaturesNamespace}{other}.", StringComparison.Ordinal))
            select $"{Path.GetFileName(file)} imports Features.{other}";
        Assert.Empty(sourceViolations);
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

    // ------------------------------------------------------------------ helpers
    private static IEnumerable<Type> SignatureTypes(Type type)
    {
        const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var types = type.GetConstructors(all).SelectMany(c => c.GetParameters()).Select(p => p.ParameterType)
            .Concat(type.GetFields(all).Select(f => f.FieldType))
            .Concat(type.GetProperties(all).Select(p => p.PropertyType))
            .Concat(type.GetMethods(all).SelectMany(m => m.GetParameters().Select(p => p.ParameterType).Append(m.ReturnType)));
        return types.SelectMany(Flatten);
    }

    private static IEnumerable<Type> Flatten(Type type)
    {
        if (type.HasElementType)
        {
            return Flatten(type.GetElementType()!);
        }
        return type.IsGenericType ? type.GetGenericArguments().SelectMany(Flatten).Append(type) : [type];
    }

    private static string FeaturesSourceDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "src", "SmartLiving.Api", "Features")))
        {
            directory = directory.Parent;
        }
        return directory is null
            ? throw new DirectoryNotFoundException("Server/src/SmartLiving.Api/Features not found above the test output.")
            : Path.Combine(directory.FullName, "src", "SmartLiving.Api", "Features");
    }

    [GeneratedRegex(@"^using SmartLiving\.Api\.Features\.(\w+)", RegexOptions.Multiline)]
    private static partial Regex FeatureImport();
}
