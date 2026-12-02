using TicketSystem.Shared.Infrastructure.Persistence;

namespace TicketSystem.Api;

/// <summary>
/// One-shot commands of the host, run instead of the web server: <c>migrate</c> applies every module migration,
/// <c>seed</c> creates the development accounts. Example: <c>dotnet run --project backend/src/Host/TicketSystem.Api -- migrate</c>.
/// </summary>
internal static class HostCommands
{
    /// <summary>Runs the command named by the first argument. Returns its exit code, or <c>null</c> when there is none.</summary>
    public static async Task<int?> TryRunAsync(WebApplication app, string[] args)
    {
        switch (args.FirstOrDefault())
        {
            case "migrate":
                await app.Services.MigrateModulesAsync();
                return 0;

            case "seed":
                if (app.Environment.IsProduction())
                {
                    await Console.Error.WriteLineAsync("Refusing to seed: the seed accounts have a known purpose and must not exist in Production.");
                    return 1;
                }

                await app.Services.SeedModulesAsync();
                return 0;

            default:
                return null;
        }
    }
}
