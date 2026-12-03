using TicketSystem.Shared.Abstractions.Domain;
using TicketSystem.Shared.Abstractions.Events;

// These types are deliberately wrong. They are never used in production; the architecture rules are
// run against them to prove each rule reports a violation (a rule never seen red proves nothing).
// The namespaces imitate the real layout: ...Domain, ...Contracts.
namespace TicketSystem.ArchitectureTests.Fixtures.BadModule.Domain
{
    /// <summary>Domain type that references ASP.NET Core and EF Core.</summary>
    public sealed class DomainThatUsesInfrastructure
    {
        public Microsoft.AspNetCore.Http.HttpContext? Context { get; }

        public static Microsoft.EntityFrameworkCore.DbContext? Db() => null;
    }

    public readonly record struct GoodId(Guid Value) : IEntityId<GoodId>
    {
        public static GoodId From(Guid value) => new(value);
    }

    public sealed class ChildEntity(GoodId id) : Entity<GoodId>(id);

    public sealed class RootAggregate(GoodId id) : AggregateRoot<GoodId>(id);

    /// <summary>Value object with a real setter and a writable field.</summary>
    public sealed record MutableMoney : ValueObject
    {
        public string? Currency;

        public decimal Amount { get; set; }
    }

    /// <summary>Value object that is fine: init-only (what a positional record produces).</summary>
    public sealed record GoodMoney(decimal Amount, string Currency) : ValueObject;
}

namespace TicketSystem.ArchitectureTests.Fixtures.BadModule
{
    /// <summary>A public handler: only the module class and controllers may be public.</summary>
    public sealed class PublicHandler;

    /// <summary>Allowed: the module entry point.</summary>
    public static class BadModuleModule;

    /// <summary>Repository over a child entity, not an aggregate root.</summary>
    public interface IChildRepository
    {
        Task<Domain.ChildEntity?> GetAsync(Domain.GoodId id);
    }

    /// <summary>Generic repository with no aggregate-root constraint.</summary>
    public interface IAnyRepository<T>;

    /// <summary>Repository over an aggregate root: allowed.</summary>
    public interface IRootRepository
    {
        Task<Domain.RootAggregate?> GetAsync(Domain.GoodId id);
    }

    /// <summary>Generic repository constrained to an aggregate root: allowed.</summary>
    public interface IConstrainedRepository<T>
        where T : AggregateRoot<Domain.GoodId>;
}

namespace TicketSystem.ArchitectureTests.Fixtures.FakeContracts
{
    /// <summary>A domain event leaked into a contracts namespace.</summary>
    public sealed class LeakedDomainEvent : IDomainEvent
    {
        public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
    }

    /// <summary>Integration event whose properties are domain types.</summary>
    public sealed class LeakyIntegrationEvent : IIntegrationEvent
    {
        public Guid EventId { get; } = Guid.NewGuid();

        public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;

        public BadModule.Domain.GoodMoney Price { get; } = new(1, "USD");

        public IReadOnlyList<BadModule.Domain.GoodId> Ids { get; } = [];
    }

    /// <summary>Flat integration event: allowed.</summary>
    public sealed class FlatIntegrationEvent : IIntegrationEvent
    {
        public Guid EventId { get; } = Guid.NewGuid();

        public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;

        public decimal Amount { get; } = 1;
    }
}

namespace TicketSystem.ArchitectureTests.Fixtures.BadModule.Application
{
    /// <summary>Allowed: a controller needs this type in its signature, so it must be public.</summary>
    public sealed record PlaceOrderCommand;

    /// <summary>Integration event declared outside contracts.</summary>
    public sealed class MisplacedIntegrationEvent : IIntegrationEvent
    {
        public Guid EventId { get; } = Guid.NewGuid();

        public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
    }
}

namespace TicketSystem.ArchitectureTests.Fixtures.BadModule.Infrastructure.Migrations
{
    /// <summary>Allowed: EF scaffolds migrations as public classes.</summary>
    public sealed class AddThings;
}

namespace TicketSystem.ArchitectureTests.Fixtures.BadModule.Infrastructure
{
    /// <summary>Stands for the module's own DbContext.</summary>
    public sealed class BadDbContext;

    /// <summary>Stands for a static SQL helper.</summary>
    public static class BadSql
    {
        public static Task RunAsync() => Task.CompletedTask;
    }
}

namespace TicketSystem.ArchitectureTests.Fixtures.BadModule.Application
{
    /// <summary>Application handler that takes the module's DbContext in its constructor.</summary>
    public sealed class HandlerThatTakesDbContext(Infrastructure.BadDbContext db)
    {
        public object Db => db;
    }

    /// <summary>Application handler that calls a static class of Infrastructure inside a method body.</summary>
    public sealed class HandlerThatCallsStaticSql
    {
        public static Task HandleAsync() => Infrastructure.BadSql.RunAsync();
    }

    /// <summary>Application handler that creates an EF Core type in a method body.</summary>
    public sealed class HandlerThatUsesEfInBody
    {
        public static object Handle() => new Microsoft.EntityFrameworkCore.DbContextOptionsBuilder();
    }

    /// <summary>Application handler that depends only on a port: allowed.</summary>
    public sealed class HandlerThatUsesPort(IGoodPort port)
    {
        public Task HandleAsync() => port.RunAsync();
    }

    public interface IGoodPort
    {
        Task RunAsync();
    }
}

namespace TicketSystem.ArchitectureTests.Fixtures.BadModule.Api
{
    /// <summary>Api type that uses the module's Infrastructure.</summary>
    public sealed class ControllerThatUsesInfrastructure
    {
        public static Task Handle() => Infrastructure.BadSql.RunAsync();
    }

    /// <summary>Api type that depends on Application only: allowed.</summary>
    public sealed class ControllerThatUsesApplication(Application.IGoodPort port)
    {
        public Task Handle() => port.RunAsync();
    }
}
