using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

using TicketSystem.Inventory.Domain.ShowtimeSeats;
using TicketSystem.Shared.Infrastructure.Persistence;

namespace TicketSystem.Inventory.Infrastructure;

/// <summary>Database of the Inventory module: schema <c>inventory</c>.</summary>
internal sealed class InventoryDbContext(DbContextOptions<InventoryDbContext> options)
    : ModuleDbContext(options, SchemaName)
{
    /// <summary>The PostgreSQL schema of the module.</summary>
    public const string SchemaName = "inventory";

    /// <summary>Gets the seats of all showtimes.</summary>
    public DbSet<ShowtimeSeat> ShowtimeSeats => Set<ShowtimeSeat>();

    /// <inheritdoc />
    protected override void ConfigureModule(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(InventoryDbContext).Assembly);
    }
}

/// <summary>Lets <c>dotnet ef migrations add</c> build the context without a running host.</summary>
internal sealed class InventoryDbContextFactory : IDesignTimeDbContextFactory<InventoryDbContext>
{
    /// <inheritdoc />
    public InventoryDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<InventoryDbContext>()
            .UseNpgsql("Host=localhost;Database=design_time_only",
                npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", InventoryDbContext.SchemaName))
            .Options;
        return new InventoryDbContext(options);
    }
}
