using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

using TicketSystem.Shared.Infrastructure.Persistence;

using BookingAggregate = TicketSystem.Booking.Domain.Bookings.Booking;

namespace TicketSystem.Booking.Infrastructure;

/// <summary>Database of the Booking module: schema <c>booking</c>.</summary>
internal sealed class BookingDbContext(DbContextOptions<BookingDbContext> options)
    : ModuleDbContext(options, SchemaName)
{
    /// <summary>The PostgreSQL schema of the module.</summary>
    public const string SchemaName = "booking";

    /// <summary>Gets the bookings, with their lines and history.</summary>
    public DbSet<BookingAggregate> Bookings => Set<BookingAggregate>();

    /// <inheritdoc />
    protected override void ConfigureModule(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BookingDbContext).Assembly);
    }
}

/// <summary>Lets <c>dotnet ef migrations add</c> build the context without a running host.</summary>
internal sealed class BookingDbContextFactory : IDesignTimeDbContextFactory<BookingDbContext>
{
    /// <inheritdoc />
    public BookingDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<BookingDbContext>()
            .UseNpgsql("Host=localhost;Database=design_time_only",
                npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", BookingDbContext.SchemaName))
            .Options;
        return new BookingDbContext(options);
    }
}
