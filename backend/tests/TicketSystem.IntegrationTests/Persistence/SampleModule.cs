using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

using TicketSystem.Shared.Abstractions.Domain;
using TicketSystem.Shared.Infrastructure.Persistence;
using TicketSystem.Shared.Infrastructure.Persistence.Outbox;

namespace TicketSystem.IntegrationTests.Persistence;

// A module that exists only in tests: it carries every convention of B14 through one real migration.

public readonly record struct SampleOrderId(Guid Value) : IEntityId<SampleOrderId>
{
    public static SampleOrderId From(Guid value) => new(value);
}

public enum SampleOrderStatus
{
    Pending,
    Paid,
}

public sealed class SampleOrder
{
    public SampleOrderId Id { get; set; }
    public SampleOrderStatus Status { get; set; }
    public DateTimeOffset PlacedAt { get; set; }
    public string CustomerName { get; set; } = "";
}

public sealed class SampleDbContext(DbContextOptions<SampleDbContext> options) : ModuleDbContext(options, "sample")
{
    public DbSet<SampleOrder> Orders => Set<SampleOrder>();

    protected override void ConfigureModule(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("btree_gist");
        modelBuilder.AddOutbox();
    }
}

/// <summary>Lets <c>dotnet ef migrations add</c> build the context without a running host.</summary>
public sealed class SampleDbContextFactory : IDesignTimeDbContextFactory<SampleDbContext>
{
    public SampleDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<SampleDbContext>()
            .UseNpgsql("Host=localhost;Database=design_time_only",
                npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", "sample"))
            .Options;
        return new SampleDbContext(options);
    }
}
