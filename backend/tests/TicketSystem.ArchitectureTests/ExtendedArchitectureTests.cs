using System.Text.RegularExpressions;

using Shouldly;

using TicketSystem.ArchitectureTests.Fixtures.BadModule;
using TicketSystem.ArchitectureTests.Fixtures.BadModule.Application;
using TicketSystem.ArchitectureTests.Fixtures.BadModule.Domain;
using TicketSystem.ArchitectureTests.Fixtures.FakeContracts;

namespace TicketSystem.ArchitectureTests;

/// <summary>
/// B18 extended rules. Each rule has two tests: green on the real assemblies, and red on a deliberately
/// bad sample (<c>Fixtures/BadSamples.cs</c>), since the real modules are still mostly empty.
/// </summary>
public sealed class ExtendedArchitectureTests
{
    private static IEnumerable<Type> ModuleTypes() =>
        ProductionAssemblies.AllModules().SelectMany(ProductionAssemblies.TypesOf);

    private static IEnumerable<Type> ModuleTypesWithGenerated() =>
        ProductionAssemblies.AllModules().SelectMany(ProductionAssemblies.AllTypesOf);

    private static IEnumerable<Type> ContractsTypes() =>
        ProductionAssemblies.AllContracts().SelectMany(ProductionAssemblies.TypesOf);

    private static bool IsContracts(Type type) =>
        type.Assembly.GetName().Name!.EndsWith(".Contracts", StringComparison.Ordinal);

    private static bool IsInternalModule(Type type) =>
        Solution.Modules.Any(m => type.Assembly.GetName().Name == Solution.Internal(m));

    [Fact]
    public void Domain_does_not_reference_infrastructure() =>
        ArchitectureRules.DomainReferencesInfrastructure(ModuleTypes()).ShouldBeEmpty();

    [Fact]
    public void Domain_rule_detects_infrastructure_reference() =>
        ArchitectureRules.DomainReferencesInfrastructure([typeof(DomainThatUsesInfrastructure), typeof(RootAggregate)])
            .ShouldBe(
            [
                $"{typeof(DomainThatUsesInfrastructure).FullName} references Microsoft.AspNetCore.Http.HttpContext",
                $"{typeof(DomainThatUsesInfrastructure).FullName} references Microsoft.EntityFrameworkCore.DbContext",
            ]);

    [Fact]
    public void Application_does_not_reference_infrastructure() =>
        ArchitectureRules.ApplicationReferencesInfrastructure(ModuleTypesWithGenerated()).ShouldBeEmpty();

    [Fact]
    public void Application_rule_detects_infrastructure_in_signature_and_body()
    {
        var violations = ArchitectureRules.ApplicationReferencesInfrastructure(
        [
            typeof(HandlerThatTakesDbContext),
            typeof(HandlerThatCallsStaticSql),
            typeof(HandlerThatUsesEfInBody),
            typeof(HandlerThatUsesPort),
        ]);

        violations.ShouldContain(v => v.StartsWith(typeof(HandlerThatTakesDbContext).FullName!, StringComparison.Ordinal)
                                      && v.Contains("BadModule.Infrastructure.BadDbContext"));
        violations.ShouldContain(v => v.StartsWith(typeof(HandlerThatCallsStaticSql).FullName!, StringComparison.Ordinal)
                                      && v.Contains("BadModule.Infrastructure.BadSql"));
        violations.ShouldContain(v => v.StartsWith(typeof(HandlerThatUsesEfInBody).FullName!, StringComparison.Ordinal)
                                      && v.Contains("Microsoft.EntityFrameworkCore"));
        violations.ShouldNotContain(v => v.Contains(nameof(HandlerThatUsesPort)));
    }

    [Fact]
    public void Api_does_not_reference_module_infrastructure() =>
        ArchitectureRules.ApiReferencesInfrastructure(ModuleTypesWithGenerated()).ShouldBeEmpty();

    [Fact]
    public void Api_rule_detects_infrastructure_reference() =>
        ArchitectureRules.ApiReferencesInfrastructure(
                [typeof(Fixtures.BadModule.Api.ControllerThatUsesInfrastructure), typeof(Fixtures.BadModule.Api.ControllerThatUsesApplication)])
            .ShouldHaveSingleItem()
            .ShouldContain("ControllerThatUsesInfrastructure");

    [Fact]
    public void Namespaces_follow_folders()
    {
        var modules = Path.Combine(Solution.Root, "src", "Modules");
        foreach (var project in Directory.GetDirectories(modules).SelectMany(Directory.GetDirectories))
        {
            var files = Directory.EnumerateFiles(project, "*.cs", SearchOption.AllDirectories)
                .Select(path => Path.GetRelativePath(project, path).Replace(Path.DirectorySeparatorChar, '/'))
                .Where(path => !path.StartsWith("obj/", StringComparison.Ordinal) && !path.StartsWith("bin/", StringComparison.Ordinal))
                .Select(path => (RelativePath: path, Namespace: DeclaredNamespace(Path.Combine(project, path))));

            ArchitectureRules.NamespaceFolderMismatches(Path.GetFileName(project), files).ShouldBeEmpty(project);
        }
    }

    [Fact]
    public void Namespace_rule_detects_file_in_wrong_namespace() =>
        ArchitectureRules.NamespaceFolderMismatches(
            "TicketSystem.Sample",
            [
                ("Application/Users/Handler.cs", "TicketSystem.Sample.Application.Users"),
                ("Application/Users/Moved.cs", "TicketSystem.Sample.Application.Login"),
                ("Infrastructure/Migrations/AddThings.cs", "TicketSystem.Sample.Whatever"),
                ("SampleModule.cs", "TicketSystem.Sample"),
            ])
            .ShouldHaveSingleItem()
            .ShouldContain("Application/Users/Moved.cs");

    private static string? DeclaredNamespace(string path)
    {
        var match = Regex.Match(File.ReadAllText(path), @"^namespace\s+([\w.]+)\s*;", RegexOptions.Multiline);
        return match.Success ? match.Groups[1].Value : null;
    }

    [Fact]
    public void Only_module_and_controllers_are_public()
    {
        foreach (var module in Solution.Modules)
        {
            ArchitectureRules.SuperfluousPublicTypes(
                    ProductionAssemblies.TypesOf(ProductionAssemblies.Module(module)), module)
                .ShouldBeEmpty(module);
        }
    }

    [Fact]
    public void Public_surface_rule_detects_public_handler() =>
        ArchitectureRules.SuperfluousPublicTypes(
                [
                    typeof(PublicHandler), typeof(BadModuleModule), typeof(Fixtures.BadModule.Application.PlaceOrderCommand),
                    typeof(Fixtures.BadModule.Infrastructure.Migrations.AddThings),
                ],
                "BadModule")
            .ShouldHaveSingleItem()
            .ShouldContain("PublicHandler");

    [Fact]
    public void Value_objects_have_no_setters() =>
        ArchitectureRules.ValueObjectsWithSetters(ModuleTypes()).ShouldBeEmpty();

    [Fact]
    public void Value_object_rule_detects_setter_and_writable_field()
    {
        var violations = ArchitectureRules.ValueObjectsWithSetters([typeof(MutableMoney), typeof(GoodMoney)]);

        violations.Count.ShouldBe(2);
        violations.ShouldAllBe(v => v.Contains("MutableMoney"));
    }

    [Fact]
    public void Repositories_only_for_aggregate_roots() =>
        ArchitectureRules.RepositoriesForNonRoots(ModuleTypes()).ShouldBeEmpty();

    [Fact]
    public void Repository_rule_detects_child_entity_and_unconstrained_generic()
    {
        var violations = ArchitectureRules.RepositoriesForNonRoots(
            [typeof(IChildRepository), typeof(IAnyRepository<>), typeof(IRootRepository), typeof(IConstrainedRepository<>)]);

        violations.Count.ShouldBe(2);
        violations.ShouldContain(v => v.Contains("IChildRepository"));
        violations.ShouldContain(v => v.Contains("IAnyRepository"));
    }

    [Fact]
    public void Domain_events_stay_inside_module() =>
        ArchitectureRules.DomainEventsInContracts(ContractsTypes()).ShouldBeEmpty();

    [Fact]
    public void Domain_event_rule_detects_event_in_contracts() =>
        ArchitectureRules.DomainEventsInContracts([typeof(LeakedDomainEvent), typeof(FlatIntegrationEvent)])
            .ShouldHaveSingleItem()
            .ShouldContain("LeakedDomainEvent");

    [Fact]
    public void Integration_events_live_in_contracts_and_are_flat() =>
        ArchitectureRules.IntegrationEventViolations(
                ModuleTypes().Concat(ContractsTypes()), IsContracts, IsInternalModule)
            .ShouldBeEmpty();

    [Fact]
    public void Integration_event_rule_detects_misplaced_and_leaky_events()
    {
        // The fixture "contracts" are the types in the FakeContracts namespace.
        var violations = ArchitectureRules.IntegrationEventViolations(
            [typeof(MisplacedIntegrationEvent), typeof(LeakyIntegrationEvent), typeof(FlatIntegrationEvent)],
            type => type.Namespace!.EndsWith("FakeContracts", StringComparison.Ordinal),
            _ => false);

        violations.ShouldContain(v => v.Contains("MisplacedIntegrationEvent") && v.Contains("outside a contracts"));
        violations.ShouldContain(v => v.Contains("LeakyIntegrationEvent") && v.Contains("GoodMoney"));
        violations.ShouldContain(v => v.Contains("LeakyIntegrationEvent") && v.Contains("GoodId"));
        violations.ShouldNotContain(v => v.Contains("FlatIntegrationEvent"));
    }
}
