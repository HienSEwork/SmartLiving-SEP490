using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using SmartLiving.BLL;
using SmartLiving.DAL.Context;
using Xunit;

namespace SmartLiving.Tests.Architecture;

/// <summary>
/// Enforces the 3-layer architecture: Api (presentation) -> BLL (business) -> DAL (data access).
/// A layer may only depend on the layer directly below it.
/// </summary>
public sealed class LayerDependencyTests
{
    private static readonly Assembly Api = typeof(Program).Assembly;
    private static readonly Assembly Bll = typeof(DependencyInjection).Assembly;
    private static readonly Assembly Dal = typeof(SmartLivingDbContext).Assembly;

    private static IEnumerable<string> ProjectReferences(Assembly assembly) =>
        assembly.GetReferencedAssemblies().Select(a => a.Name!).Where(n => n.StartsWith("SmartLiving.", StringComparison.Ordinal));

    [Fact]
    public void ApiReferencesOnlyBll() =>
        Assert.Equal(["SmartLiving.BLL"], ProjectReferences(Api).Order());

    [Fact]
    public void BllReferencesOnlyDal() =>
        Assert.Equal(["SmartLiving.DAL"], ProjectReferences(Bll).Order());

    [Fact]
    public void DalReferencesNoOtherLayer() =>
        Assert.Empty(ProjectReferences(Dal));

    [Fact]
    public void ControllersDependOnlyOnServiceInterfaces()
    {
        var controllers = Api.GetTypes().Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract);
        foreach (var controller in controllers)
        {
            foreach (var parameter in controller.GetConstructors().SelectMany(c => c.GetParameters()))
            {
                Assert.True(parameter.ParameterType.IsInterface
                            && parameter.ParameterType.Namespace == "SmartLiving.BLL.Services.Interfaces",
                    $"{controller.Name} depends on {parameter.ParameterType.FullName}; controllers may only use BLL service interfaces.");
            }
        }
    }

    [Fact]
    public void ControllersLiveInControllersFolder()
    {
        var misplaced = Api.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && t.Namespace != "SmartLiving.Api.Controllers")
            .Select(t => t.FullName);
        Assert.Empty(misplaced);
    }

    [Fact]
    public void EveryServiceHasInterfaceAndEveryRepositoryHasInterface()
    {
        var missing = DeclaredClasses(Bll, "SmartLiving.BLL.Services.Implementations")
            .Concat(DeclaredClasses(Dal, "SmartLiving.DAL.Repositories.Implementations")
                .Where(t => !t.IsGenericType && t.Name != "UnitOfWork"))
            .Where(t => t.GetInterface($"I{t.Name}") is null)
            .Select(t => t.FullName);

        Assert.Empty(missing);
    }

    private static IEnumerable<Type> DeclaredClasses(Assembly assembly, string ns) =>
        assembly.GetTypes().Where(t => t.Namespace == ns && t is { IsClass: true, IsAbstract: false, IsNested: false }
                                       && !t.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), false));
}
