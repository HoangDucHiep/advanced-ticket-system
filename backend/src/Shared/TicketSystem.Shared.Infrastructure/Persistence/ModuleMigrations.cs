using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace TicketSystem.Shared.Infrastructure.Persistence;

/// <summary>Applies the pending migrations of one module. Every module with a <c>DbContext</c> registers one (B14).</summary>
public interface IModuleMigration
{
    /// <summary>Applies the pending migrations of the module's schema.</summary>
    Task MigrateAsync(CancellationToken ct);
}

/// <summary>Registers and runs the module migrations.</summary>
public static class ModuleMigrations
{
    /// <summary>The configuration key that makes the host migrate every module at startup (Development and tests only).</summary>
    public const string MigrateOnStartupKey = "Database:MigrateOnStartup";

    /// <summary>Registers the migration of <typeparamref name="TContext"/>, the context of schema <paramref name="schema"/>.</summary>
    public static IServiceCollection AddModuleMigration<TContext>(this IServiceCollection services, string schema)
        where TContext : ModuleDbContext =>
        services.AddSingleton<IModuleMigration>(provider => new ModuleMigration<TContext>(provider, schema));

    /// <summary>Applies the migrations of every registered module, one after another.</summary>
    public static async Task MigrateModulesAsync(this IServiceProvider services, CancellationToken ct = default)
    {
        foreach (var migration in services.GetServices<IModuleMigration>())
        {
            await migration.MigrateAsync(ct);
        }
    }

    /// <summary>Makes the host apply every module migration before it starts serving requests.</summary>
    public static IServiceCollection AddMigrateOnStartup(this IServiceCollection services) =>
        services.AddHostedService<MigrateOnStartupService>();

    private sealed class ModuleMigration<TContext>(IServiceProvider services, string schema) : IModuleMigration
        where TContext : ModuleDbContext
    {
        public Task MigrateAsync(CancellationToken ct) => ModuleMigrator.MigrateAsync<TContext>(services, schema, ct);
    }

    private sealed class MigrateOnStartupService(IServiceProvider services) : IHostedService
    {
        public Task StartAsync(CancellationToken cancellationToken) => services.MigrateModulesAsync(cancellationToken);

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
