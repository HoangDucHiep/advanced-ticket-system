using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

using TicketSystem.Payment.Domain.Events;
using TicketSystem.Payment.Domain.Intents;
using TicketSystem.Shared.Infrastructure.Persistence;

namespace TicketSystem.Payment.Infrastructure;

/// <summary>Database of the Payment module: schema <c>payment</c>.</summary>
internal sealed class PaymentDbContext(DbContextOptions<PaymentDbContext> options)
    : ModuleDbContext(options, SchemaName)
{
    /// <summary>The PostgreSQL schema of the module.</summary>
    public const string SchemaName = "payment";

    /// <summary>Gets the payment intents.</summary>
    public DbSet<PaymentIntent> Intents => Set<PaymentIntent>();

    /// <summary>Gets the notifications received from the payment provider.</summary>
    public DbSet<PaymentEvent> Events => Set<PaymentEvent>();

    /// <inheritdoc />
    protected override void ConfigureModule(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PaymentDbContext).Assembly);
    }
}

/// <summary>Lets <c>dotnet ef migrations add</c> build the context without a running host.</summary>
internal sealed class PaymentDbContextFactory : IDesignTimeDbContextFactory<PaymentDbContext>
{
    /// <inheritdoc />
    public PaymentDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<PaymentDbContext>()
            .UseNpgsql("Host=localhost;Database=design_time_only",
                npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", PaymentDbContext.SchemaName))
            .Options;
        return new PaymentDbContext(options);
    }
}
