using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Npgsql;

namespace TicketSystem.Shared.Infrastructure.Persistence;

/// <summary>Applies the pending migrations of one module.</summary>
/// <remarks>
/// Runs on its own connection and the context is built without the unit-of-work guard: Npgsql probes
/// the database with a statement that may fail, which would abort a surrounding transaction.
/// </remarks>
public static class ModuleMigrator
{
    public static async Task MigrateAsync<TContext>(
        IServiceProvider services, string schema, CancellationToken cancellationToken = default)
        where TContext : ModuleDbContext
    {
        var options = new DbContextOptionsBuilder<TContext>()
            .UseNpgsql(
                services.GetRequiredService<NpgsqlDataSource>(),
                npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", schema))
            .Options;

        await using var context = ActivatorUtilities.CreateInstance<TContext>(services, options);
        await context.Database.MigrateAsync(cancellationToken);
    }
}
