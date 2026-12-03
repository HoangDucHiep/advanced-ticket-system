using Shouldly;

namespace TicketSystem.ArchitectureTests;

/// <summary>ADR-0017 / ADR-0018: use cases are called through their handler interface, never through a mediator.</summary>
public sealed class PackageRulesTests
{
    [Fact]
    public void No_mediator_dependency()
    {
        Solution.Projects.Values
            .Where(project => project.PackageReferences.Any(p => p.StartsWith("MediatR", StringComparison.OrdinalIgnoreCase)))
            .Select(project => project.Name)
            .ShouldBeEmpty();

        File.ReadAllText(Path.Combine(Solution.Root, "Directory.Packages.props"))
            .ShouldNotContain("MediatR", Case.Insensitive);
    }

    /// <summary>The only project that may reference the Stripe SDK (rule 7): Stripe types never leave the Payment module.</summary>
    private const string StripeOwner = "TicketSystem.Payment";

    [Fact]
    public void Rule7_Only_Payment_references_the_Stripe_package() =>
        ProjectsReferencingStripeOutsideOwner(Solution.Projects.Values).ShouldBeEmpty();

    [Fact]
    public void Rule7_detects_a_project_that_references_Stripe()
    {
        var bad = new ProjectInfo(
            "TicketSystem.Booking",
            new HashSet<string>(),
            new HashSet<string> { "Stripe.net" },
            new HashSet<string>());
        var owner = bad with { Name = StripeOwner };

        ProjectsReferencingStripeOutsideOwner([bad, owner]).ShouldBe(["TicketSystem.Booking"]);
    }

    private static List<string> ProjectsReferencingStripeOutsideOwner(IEnumerable<ProjectInfo> projects) =>
        projects
            .Where(project => project.Name != StripeOwner
                              && project.PackageReferences.Any(p => p.StartsWith("Stripe", StringComparison.OrdinalIgnoreCase)))
            .Select(project => project.Name)
            .ToList();
}
