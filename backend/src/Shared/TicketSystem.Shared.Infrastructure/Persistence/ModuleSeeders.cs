using Microsoft.Extensions.DependencyInjection;

namespace TicketSystem.Shared.Infrastructure.Persistence;

/// <summary>Creates the development data of one module. Must be idempotent: running it twice changes nothing.</summary>
public interface IModuleSeeder
{
    /// <summary>Creates whatever is missing.</summary>
    Task SeedAsync(CancellationToken ct);
}

/// <summary>Runs the module seeders (<c>dotnet run --project backend/src/Host/TicketSystem.Api -- seed</c>).</summary>
public static class ModuleSeeders
{
    /// <summary>Runs every registered <see cref="IModuleSeeder"/>, one after another.</summary>
    public static async Task SeedModulesAsync(this IServiceProvider services, CancellationToken ct = default)
    {
        foreach (var seeder in services.GetServices<IModuleSeeder>())
        {
            await seeder.SeedAsync(ct);
        }
    }
}
