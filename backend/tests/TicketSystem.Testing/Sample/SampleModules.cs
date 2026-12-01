using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Npgsql;

using TicketSystem.Shared.Infrastructure.Application;
using TicketSystem.Shared.Infrastructure.Persistence;
using TicketSystem.Testing.Sample.Audit;
using TicketSystem.Testing.Sample.Seats.Application;
using TicketSystem.Testing.Sample.Seats.Infrastructure;

namespace TicketSystem.Testing.Sample;

/// <summary>
/// The sample module (B18): two small modules that exist only in test code and walk through every convention, so the
/// foundation is proven before the first real module. Seats owns the aggregate, the use case and the endpoint;
/// Audit reacts to the integration event of Seats in the same transaction.
/// </summary>
public static class SampleModules
{
    /// <summary>
    /// Registers the DbContexts, the handlers (assembly scan, B6) and the seat repository chosen by
    /// <see cref="UnsafeVariants.SettingName"/>. The host provides the unit of work.
    /// </summary>
    public static IServiceCollection AddSampleModule(this IServiceCollection services)
    {
        services.AddModuleDbContext<SeatsDbContext>(SeatsDbContext.SchemaName);
        services.AddModuleDbContext<AuditDbContext>(AuditDbContext.SchemaName);
        services.AddApplicationHandlers(typeof(SampleModules).Assembly);

        services.AddSingleton<SeatClaimGap>();
        services.AddSingleton<AuditFailureSwitch>();
        services.AddScoped(typeof(ISeatRepository), provider =>
        {
            var variant = provider.GetRequiredService<IConfiguration>()[UnsafeVariants.SettingName];
            return ActivatorUtilities.CreateInstance(provider, UnsafeVariants.SeatRepositoryFor(variant));
        });

        return services;
    }

    /// <summary>Applies the migrations of every sample schema to the database behind <paramref name="connectionString"/>.</summary>
    public static async Task MigrateAsync(string connectionString)
    {
        var services = new ServiceCollection();
        services.AddNpgsqlDataSource(connectionString);
        await using var provider = services.BuildServiceProvider();

        await ModuleMigrator.MigrateAsync<SeatsDbContext>(provider, SeatsDbContext.SchemaName);
        await ModuleMigrator.MigrateAsync<AuditDbContext>(provider, AuditDbContext.SchemaName);
    }

    /// <summary>Inserts a free seat with <paramref name="label"/> through plain SQL, bypassing the aggregate.</summary>
    public static async Task SeedSeatAsync(string connectionString, string label)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            "INSERT INTO sample_seats.seats (id, label) VALUES (@id, @label)", connection);
        command.Parameters.AddWithValue("id", Guid.CreateVersion7());
        command.Parameters.AddWithValue("label", label);
        await command.ExecuteNonQueryAsync();
    }
}
