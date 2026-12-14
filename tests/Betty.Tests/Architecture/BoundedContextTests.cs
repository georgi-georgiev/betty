using Betty.SharedKernel;
using NetArchTest.Rules;

namespace Betty.Tests.Architecture;

/// <summary>
/// Keeps the bounded contexts in src/Betty separable, so any of them can become its own project or service.
/// Folder = namespace: Betty.SharedKernel, Betty.Games, Betty.Wallets, Betty.Cli.
/// </summary>
public sealed class BoundedContextTests
{
    private const string Root = "Betty";
    private const string SharedKernel = "Betty.SharedKernel";
    private const string Cli = "Betty.Cli";

    /// <summary>Contexts with a public <c>.Contracts</c> namespace and private internals.</summary>
    public static TheoryData<string> Contexts => new() { "Betty.Games", "Betty.Wallets" };

    private static readonly string[] AllNamespaces = [SharedKernel, Cli, "Betty.Games", "Betty.Wallets"];

    private static Types App => Types.InAssembly(typeof(Money).Assembly);

    /// <summary>Full names of a context's types outside its Contracts namespace: what nobody else may use.</summary>
    private static string[] InternalsOf(string context) =>
        App.That().ResideInNamespace(context)
            .And().DoNotResideInNamespace($"{context}.Contracts")
            .GetTypes()
            .Select(t => t.FullName!)
            .ToArray();

    private static void AssertPasses(TestResult result, string rule) =>
        Assert.True(
            result.IsSuccessful,
            $"{rule}. Violations: {string.Join(", ", result.FailingTypeNames ?? [])}");

    [Fact]
    public void EveryType_BelongsToAKnownContext()
    {
        // Program (the composition root) has no namespace; everything else must sit in a known context folder,
        // otherwise it escapes the rules below.
        var stray = App.That().ResideInNamespace(Root).GetTypes()
            .Where(t => !AllNamespaces.Any(ns => t.Namespace == ns || t.Namespace!.StartsWith(ns + ".")))
            .Select(t => t.FullName);

        Assert.Empty(stray);
    }

    [Fact]
    public void SharedKernel_DependsOnNoContext() =>
        AssertPasses(
            App.That().ResideInNamespace(SharedKernel)
                .ShouldNot().HaveDependencyOnAny("Betty.Games", "Betty.Wallets", Cli)
                .GetResult(),
            "The shared kernel must not know about any bounded context");

    [Theory]
    [MemberData(nameof(Contexts))]
    public void OtherCode_UsesOnlyTheContractsOfAContext(string context) =>
        AssertPasses(
            App.That().ResideInNamespace(Root).And().DoNotResideInNamespace(context)
                .ShouldNot().HaveDependencyOnAny(InternalsOf(context))
                .GetResult(),
            $"Code outside {context} may use only {context}.Contracts");

    [Theory]
    [MemberData(nameof(Contexts))]
    public void Contracts_DependOnlyOnTheSharedKernel(string context)
    {
        var forbidden = AllNamespaces
            .Where(ns => ns != SharedKernel && ns != context)
            .Concat(InternalsOf(context))
            .ToArray();

        AssertPasses(
            App.That().ResideInNamespace($"{context}.Contracts")
                .ShouldNot().HaveDependencyOnAny(forbidden)
                .GetResult(),
            $"{context}.Contracts must depend only on the shared kernel, so it can ship as its own package");
    }

    [Fact]
    public void Contexts_DoNotDependOnTheFrontEnd() =>
        AssertPasses(
            App.That().ResideInNamespace(Root).And().DoNotResideInNamespace(Cli)
                .ShouldNot().HaveDependencyOn(Cli)
                .GetResult(),
            "Bounded contexts must not depend on the console front end");

    [Theory]
    [MemberData(nameof(Contexts))]
    public void Domain_DoesNotDependOnApplicationOrInfrastructure(string context) =>
        AssertPasses(
            App.That().ResideInNamespace($"{context}.Domain")
                .ShouldNot().HaveDependencyOnAny($"{context}.Application", $"{context}.Infrastructure")
                .GetResult(),
            $"{context}.Domain must not depend on outer layers");

    [Theory]
    [MemberData(nameof(Contexts))]
    public void Application_DoesNotDependOnInfrastructure(string context) =>
        AssertPasses(
            App.That().ResideInNamespace($"{context}.Application")
                .ShouldNot().HaveDependencyOn($"{context}.Infrastructure")
                .GetResult(),
            $"{context}.Application must reach storage and I/O only through ports");
}
