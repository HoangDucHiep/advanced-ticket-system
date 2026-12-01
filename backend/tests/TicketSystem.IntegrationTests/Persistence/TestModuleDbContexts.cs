using Microsoft.EntityFrameworkCore;

using TicketSystem.Shared.Infrastructure.Persistence;

namespace TicketSystem.IntegrationTests.Persistence;

// Two DbContexts simulate two modules, each with its own schema, following ADR-0008.

public sealed class Note
{
    public Guid Id { get; set; }
    public string Text { get; set; } = "";
}

public sealed class AlphaDbContext(DbContextOptions<AlphaDbContext> options) : ModuleDbContext(options, "alpha")
{
    public DbSet<Note> Notes => Set<Note>();

    protected override void ConfigureModule(ModelBuilder modelBuilder) =>
        modelBuilder.Entity<Note>().ToTable("notes");
}

public sealed class BetaDbContext(DbContextOptions<BetaDbContext> options) : ModuleDbContext(options, "beta")
{
    public DbSet<Note> Notes => Set<Note>();

    protected override void ConfigureModule(ModelBuilder modelBuilder) =>
        modelBuilder.Entity<Note>().ToTable("notes");
}
