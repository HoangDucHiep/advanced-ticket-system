using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

using TicketSystem.Scheduling.Domain.Movies;
using TicketSystem.Scheduling.Domain.Rooms;
using TicketSystem.Scheduling.Domain.Showtimes;
using TicketSystem.Shared.Infrastructure.Persistence;

namespace TicketSystem.Scheduling.Infrastructure;

/// <summary>Database of the Scheduling module: schema <c>scheduling</c>.</summary>
internal sealed class SchedulingDbContext(DbContextOptions<SchedulingDbContext> options)
    : ModuleDbContext(options, SchemaName)
{
    /// <summary>The PostgreSQL schema of the module.</summary>
    public const string SchemaName = "scheduling";

    /// <summary>Gets the movie catalog.</summary>
    public DbSet<Movie> Movies => Set<Movie>();

    /// <summary>Gets the rooms.</summary>
    public DbSet<Room> Rooms => Set<Room>();

    /// <summary>Gets the seats of all rooms; read directly to build the event for Inventory.</summary>
    public DbSet<RoomSeat> RoomSeats => Set<RoomSeat>();

    /// <summary>Gets the showtimes.</summary>
    public DbSet<Showtime> Showtimes => Set<Showtime>();

    /// <inheritdoc />
    protected override void ConfigureModule(ModelBuilder modelBuilder)
    {
        // The exclusion constraint of showtimes compares a room with "=", which needs this extension.
        // It is declared in the migration because Testcontainers does not run init scripts.
        modelBuilder.HasPostgresExtension("btree_gist");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SchedulingDbContext).Assembly);
    }
}

/// <summary>Lets <c>dotnet ef migrations add</c> build the context without a running host.</summary>
internal sealed class SchedulingDbContextFactory : IDesignTimeDbContextFactory<SchedulingDbContext>
{
    /// <inheritdoc />
    public SchedulingDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<SchedulingDbContext>()
            .UseNpgsql("Host=localhost;Database=design_time_only",
                npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", SchedulingDbContext.SchemaName))
            .Options;
        return new SchedulingDbContext(options);
    }
}
