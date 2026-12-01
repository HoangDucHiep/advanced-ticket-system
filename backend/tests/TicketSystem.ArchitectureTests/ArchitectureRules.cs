using System.Reflection;

using Microsoft.AspNetCore.Mvc;

using TicketSystem.Shared.Abstractions.Domain;
using TicketSystem.Shared.Abstractions.Events;

namespace TicketSystem.ArchitectureTests;

/// <summary>
/// The extended architecture rules (building-blocks B18). Each rule is a pure function over a set of
/// types and returns human-readable violations, so the same logic runs on the real assemblies and on
/// the deliberately bad samples in <c>Fixtures/</c>, which proves each rule can fail.
/// </summary>
public static class ArchitectureRules
{
    private const BindingFlags AllDeclared =
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    private static readonly string[] ForbiddenInDomain =
        ["Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore", "Npgsql", "Dapper"];

    /// <summary>Types in a <c>Domain</c> namespace must not reference EF Core, ASP.NET Core, Npgsql or Dapper.</summary>
    public static IReadOnlyList<string> DomainReferencesInfrastructure(IEnumerable<Type> types) =>
        types
            .Where(IsInDomainNamespace)
            .SelectMany(type => SignatureTypes(type)
                .Where(used => ForbiddenInDomain.Any(prefix => IsInNamespace(used, prefix)))
                .Select(used => $"{type.FullName} references {used.FullName}"))
            .Distinct()
            .ToList();

    private static readonly string[] ApiSurfaceSuffixes = ["Command", "Query", "Request", "Response"];

    /// <summary>
    /// A module assembly exposes publicly only <c>&lt;Module&gt;Module</c>, controllers, and the command / query /
    /// request / response types of the <c>.Application</c> namespace that a controller takes or returns: a public
    /// controller cannot use an internal type in its signature (CS0051), so those types must be public (C-10, B18).
    /// </summary>
    public static IReadOnlyList<string> SuperfluousPublicTypes(IEnumerable<Type> types, string module) =>
        types
            .Where(t => t.IsVisible)
            .Where(t => !(t.DeclaringType is null && t.Name == $"{module}Module")
                        && !typeof(ControllerBase).IsAssignableFrom(t)
                        && !IsApiSurfaceType(t))
            .Select(t => $"{t.FullName} is public but is neither {module}Module, a controller nor an Application command/query/request/response")
            .ToList();

    private static bool IsApiSurfaceType(Type type) =>
        (type.Namespace ?? string.Empty).Split('.').Contains("Application")
        && ApiSurfaceSuffixes.Any(suffix => type.Name.EndsWith(suffix, StringComparison.Ordinal));

    /// <summary>
    /// Value objects are immutable. Init-only properties are allowed: a positional <c>record</c> compiles
    /// its parameters to init-only properties (ADR-0018 / B9 say "init-only / positional"), and init cannot
    /// be called after construction. A plain <c>set</c> or a writable field is a violation.
    /// </summary>
    public static IReadOnlyList<string> ValueObjectsWithSetters(IEnumerable<Type> types) =>
        types
            .Where(t => t != typeof(ValueObject) && typeof(ValueObject).IsAssignableFrom(t))
            .SelectMany(type =>
            {
                var setters = type.GetProperties(AllDeclared)
                    .Where(p => p.SetMethod is { IsPrivate: false } set && !IsInitOnly(set))
                    .Select(p => $"{type.FullName}.{p.Name} has a non-init setter");
                var fields = type.GetFields(AllDeclared)
                    .Where(f => !f.IsPrivate && !f.IsInitOnly && !f.IsLiteral && !f.IsStatic)
                    .Select(f => $"{type.FullName}.{f.Name} is a writable field");
                return setters.Concat(fields);
            })
            .ToList();

    /// <summary>
    /// A type or interface named <c>*Repository</c> may only mention aggregate roots, never a child
    /// <c>Entity&lt;TId&gt;</c>. A generic repository must constrain its type parameter to an aggregate root.
    /// </summary>
    public static IReadOnlyList<string> RepositoriesForNonRoots(IEnumerable<Type> types)
    {
        var violations = new List<string>();
        foreach (var repository in types.Where(t => t.Name.Split('`')[0].EndsWith("Repository", StringComparison.Ordinal)))
        {
            violations.AddRange(SignatureTypes(repository)
                .Where(used => IsEntity(used) && !IsAggregateRoot(used))
                .Select(used => $"{repository.FullName} references non-root entity {used.FullName}"));

            if (repository.IsGenericTypeDefinition)
            {
                violations.AddRange(repository.GetGenericArguments()
                    .Where(arg => !arg.GetGenericParameterConstraints().Any(IsAggregateRoot))
                    .Select(arg => $"{repository.FullName}<{arg.Name}> is not constrained to an AggregateRoot"));
            }
        }

        return violations.Distinct().ToList();
    }

    /// <summary>Domain events are internal to a module and must never be part of a .Contracts assembly.</summary>
    public static IReadOnlyList<string> DomainEventsInContracts(IEnumerable<Type> contractsTypes) =>
        contractsTypes
            .Where(t => typeof(IDomainEvent).IsAssignableFrom(t))
            .Select(t => $"{t.FullName} is an IDomainEvent inside a contracts assembly")
            .ToList();

    /// <summary>
    /// Every <see cref="IIntegrationEvent"/> lives in contracts (<paramref name="isContracts"/>) and is flat:
    /// no property type comes from a module's internal assembly (<paramref name="isInternalModuleType"/>),
    /// a <c>Domain</c> namespace, or the shared domain primitives (ADR-0019).
    /// </summary>
    public static IReadOnlyList<string> IntegrationEventViolations(
        IEnumerable<Type> allModuleTypes,
        Func<Type, bool> isContracts,
        Func<Type, bool> isInternalModuleType)
    {
        var violations = new List<string>();
        foreach (var type in allModuleTypes.Where(t => t is { IsInterface: false, IsAbstract: false }
                                                        && typeof(IIntegrationEvent).IsAssignableFrom(t)))
        {
            if (!isContracts(type))
            {
                violations.Add($"{type.FullName} is an IIntegrationEvent outside a contracts assembly");
            }

            var properties = type.GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .SelectMany(p => Flatten(p.PropertyType));
            violations.AddRange(properties
                .Where(used => isInternalModuleType(used)
                               || IsInDomainNamespace(used)
                               || IsInNamespace(used, "TicketSystem.Shared.Abstractions.Domain"))
                .Select(used => $"{type.FullName} exposes domain/internal type {used.FullName}"));
        }

        return violations.Distinct().ToList();
    }

    private static bool IsInitOnly(MethodInfo setter) =>
        setter.ReturnParameter.GetRequiredCustomModifiers()
            .Any(m => m.FullName == "System.Runtime.CompilerServices.IsExternalInit");

    private static bool IsEntity(Type type) => IsSubclassOfOpenGeneric(type, typeof(Entity<>));

    private static bool IsAggregateRoot(Type type) => IsSubclassOfOpenGeneric(type, typeof(AggregateRoot<>));

    private static bool IsSubclassOfOpenGeneric(Type type, Type openGeneric)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (current.IsGenericType && current.GetGenericTypeDefinition() == openGeneric)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsInNamespace(Type type, string ns) =>
        type.Namespace is { } n && (n == ns || n.StartsWith(ns + ".", StringComparison.Ordinal));

    private static bool IsInDomainNamespace(Type type) =>
        type.Namespace?.Split('.').Contains("Domain") ?? false;

    /// <summary>Unwraps arrays, by-refs and generic arguments to the set of concrete types mentioned.</summary>
    private static IEnumerable<Type> Flatten(Type type)
    {
        if (type.HasElementType)
        {
            foreach (var inner in Flatten(type.GetElementType()!))
            {
                yield return inner;
            }

            yield break;
        }

        if (type.IsGenericParameter)
        {
            yield break;
        }

        yield return type.IsGenericType ? type.GetGenericTypeDefinition() : type;
        if (type.IsGenericType)
        {
            foreach (var argument in type.GetGenericArguments().SelectMany(Flatten))
            {
                yield return argument;
            }
        }
    }

    /// <summary>
    /// Every type a type's declaration mentions: bases, interfaces, member signatures and local variables.
    /// Method bodies are not scanned beyond local variable types; that is a documented limit of plain reflection.
    /// </summary>
    private static IEnumerable<Type> SignatureTypes(Type type)
    {
        var found = new List<Type>();
        if (type.BaseType is not null)
        {
            found.AddRange(Flatten(type.BaseType));
        }

        foreach (var contract in type.GetInterfaces())
        {
            found.AddRange(Flatten(contract));
        }

        if (type.IsGenericTypeDefinition)
        {
            foreach (var constraint in type.GetGenericArguments().SelectMany(a => a.GetGenericParameterConstraints()))
            {
                found.AddRange(Flatten(constraint));
            }
        }

        foreach (var field in type.GetFields(AllDeclared))
        {
            found.AddRange(Flatten(field.FieldType));
        }

        foreach (var property in type.GetProperties(AllDeclared))
        {
            found.AddRange(Flatten(property.PropertyType));
        }

        foreach (var method in type.GetMethods(AllDeclared).Cast<MethodBase>().Concat(type.GetConstructors(AllDeclared)))
        {
            found.AddRange(method.GetParameters().SelectMany(p => Flatten(p.ParameterType)));
            if (method is MethodInfo info)
            {
                found.AddRange(Flatten(info.ReturnType));
            }

            var locals = method.GetMethodBody()?.LocalVariables;
            if (locals is not null)
            {
                found.AddRange(locals.SelectMany(l => Flatten(l.LocalType)));
            }
        }

        return found.Where(t => t != type);
    }
}
