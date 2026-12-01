using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

using TicketSystem.Shared.Infrastructure.Persistence;
using TicketSystem.Testing.Sample.Seats.Domain;

namespace TicketSystem.Testing.Sample.Seats.Infrastructure;

/// <summary>Database of the sample Seats module.</summary>
public sealed class SeatsDbContext(DbContextOptions<SeatsDbContext> options)
    : ModuleDbContext(options, SchemaName)
{
    /// <summary>The PostgreSQL schema of the module.</summary>
    public const string SchemaName = "sample_seats";

    /// <summary>Gets the seats.</summary>
    public DbSet<Seat> Seats => Set<Seat>();

    /// <inheritdoc />
    protected override void ConfigureModule(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Seat>(seat =>
        {
            seat.ToTable("seats");
            seat.HasKey(s => s.Id);
            seat.Property(s => s.Id).ValueGeneratedNever();
            seat.Property(s => s.Label)
                .HasConversion(label => label.Value, value => SeatLabel.FromDatabase(value))
                .HasMaxLength(8);
            seat.HasIndex(s => s.Label).IsUnique();
        });
    }
}

/// <summary>Lets <c>dotnet ef migrations add</c> build the context without a running host.</summary>
public sealed class SeatsDbContextFactory : IDesignTimeDbContextFactory<SeatsDbContext>
{
    /// <inheritdoc />
    public SeatsDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<SeatsDbContext>()
            .UseNpgsql("Host=localhost;Database=design_time_only",
                npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", SeatsDbContext.SchemaName))
            .Options;
        return new SeatsDbContext(options);
    }
}
