using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

using TicketSystem.Shared.Infrastructure.Persistence;
using TicketSystem.Ticketing.Domain.Tickets;

namespace TicketSystem.Ticketing.Infrastructure;

/// <summary>Database of the Ticketing module: schema <c>ticketing</c>.</summary>
internal sealed class TicketingDbContext(DbContextOptions<TicketingDbContext> options)
    : ModuleDbContext(options, SchemaName)
{
    /// <summary>The PostgreSQL schema of the module.</summary>
    public const string SchemaName = "ticketing";

    /// <summary>Gets the tickets.</summary>
    public DbSet<Ticket> Tickets => Set<Ticket>();

    /// <inheritdoc />
    protected override void ConfigureModule(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TicketingDbContext).Assembly);
    }
}

/// <summary>Lets <c>dotnet ef migrations add</c> build the context without a running host.</summary>
internal sealed class TicketingDbContextFactory : IDesignTimeDbContextFactory<TicketingDbContext>
{
    /// <inheritdoc />
    public TicketingDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<TicketingDbContext>()
            .UseNpgsql("Host=localhost;Database=design_time_only",
                npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", TicketingDbContext.SchemaName))
            .Options;
        return new TicketingDbContext(options);
    }
}
