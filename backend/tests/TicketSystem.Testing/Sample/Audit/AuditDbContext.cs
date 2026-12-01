using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

using TicketSystem.Shared.Infrastructure.Persistence;

namespace TicketSystem.Testing.Sample.Audit;

/// <summary>Database of the second sample module, in its own schema (ADR-0008).</summary>
public sealed class AuditDbContext(DbContextOptions<AuditDbContext> options)
    : ModuleDbContext(options, SchemaName)
{
    /// <summary>The PostgreSQL schema of the module.</summary>
    public const string SchemaName = "sample_audit";

    /// <summary>Gets the audit entries.</summary>
    public DbSet<AuditEntry> Entries => Set<AuditEntry>();

    /// <inheritdoc />
    protected override void ConfigureModule(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AuditEntry>(entry =>
        {
            entry.ToTable("entries");
            entry.HasKey(e => e.Id);
            entry.Property(e => e.Id).ValueGeneratedNever();
        });
    }
}

/// <summary>Lets <c>dotnet ef migrations add</c> build the context without a running host.</summary>
public sealed class AuditDbContextFactory : IDesignTimeDbContextFactory<AuditDbContext>
{
    /// <inheritdoc />
    public AuditDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AuditDbContext>()
            .UseNpgsql("Host=localhost;Database=design_time_only",
                npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", AuditDbContext.SchemaName))
            .Options;
        return new AuditDbContext(options);
    }
}
