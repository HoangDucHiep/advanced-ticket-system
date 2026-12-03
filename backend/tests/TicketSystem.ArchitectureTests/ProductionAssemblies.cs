using System.Reflection;
using System.Runtime.CompilerServices;

namespace TicketSystem.ArchitectureTests;

/// <summary>
/// Loads the built production assemblies for the reflection-based architecture rules.
/// </summary>
/// <remarks>
/// Design choice for "how does a test load built assemblies without creating a new dependency inside a
/// module": this test project references the Host project, and the Host already references every module.
/// A test depending on production code is normal; no module depends back on the test project, so the
/// production dependency graph gains no edge. The assemblies are resolved by name from the output folder
/// (the Host's transitive references are copied there), so no marker type is needed in the .Contracts
/// projects. Plain System.Reflection is enough for these rules; a library such as NetArchTest or
/// ArchUnitNET would add a package for checks that are a few lines of reflection here, and the rules
/// must also run against hand-built bad samples, which is trivial with plain type sets.
/// </remarks>
public static class ProductionAssemblies
{
    public static Assembly Module(string module) => Assembly.Load(Solution.Internal(module));

    public static Assembly Contracts(string module) => Assembly.Load(Solution.Contracts(module));

    public static IEnumerable<Assembly> AllModules() => Solution.Modules.Select(Module);

    public static IEnumerable<Assembly> AllContracts() => Solution.Modules.Select(Contracts);

    /// <summary>Every type of an assembly, without compiler-generated closures and state machines.</summary>
    public static IEnumerable<Type> TypesOf(Assembly assembly) =>
        assembly.GetTypes().Where(t => !t.IsDefined(typeof(CompilerGeneratedAttribute), false));

    /// <summary>Every type of an assembly including compiler-generated ones (async state machines hold the body of async methods).</summary>
    public static IEnumerable<Type> AllTypesOf(Assembly assembly) => assembly.GetTypes();
}
