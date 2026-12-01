using Npgsql;

using Respawn;
using Respawn.Graph;

namespace TicketSystem.Testing;

/// <summary>
/// Clears data between tests with Respawn (B18). The EF migration history table of every schema is excluded:
/// deleting it would make the next migration run try to create tables that already exist.
/// </summary>
public static class DatabaseReset
{
    /// <summary>Table names EF uses for the migration history (ours, and EF's default).</summary>
    private static readonly string[] HistoryTables = ["__ef_migrations_history", "__EFMigrationsHistory"];

    /// <summary>Deletes all rows from all tables except the migration history of every schema.</summary>
    public static async Task ResetAsync(string connectionString)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        var ignore = new List<Table>();
        await using (var command = new NpgsqlCommand(
            "SELECT table_schema, table_name FROM information_schema.tables WHERE table_name = ANY(@names)",
            connection))
        {
            command.Parameters.AddWithValue("names", HistoryTables);
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                ignore.Add(new Table(reader.GetString(0), reader.GetString(1)));
            }
        }

        var respawner = await Respawner.CreateAsync(connection, new RespawnerOptions
        {
            DbAdapter = DbAdapter.Postgres,
            TablesToIgnore = [.. ignore],
        });
        await respawner.ResetAsync(connection);
    }
}
