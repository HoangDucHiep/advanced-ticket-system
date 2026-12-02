using Npgsql;

namespace TicketSystem.Testing;

/// <summary>Reads the database through its own connection, so a test only sees what is committed.</summary>
public static class TestSql
{
    /// <summary>Runs <paramref name="sql"/> and returns the first column of the first row, or default when there is none.</summary>
    public static async Task<T?> ScalarAsync<T>(
        string connectionString, string sql, params (string Name, object Value)[] parameters)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        var result = await command.ExecuteScalarAsync();
        return result is null or DBNull ? default : (T)result;
    }

    /// <summary>Runs a statement that returns no rows (an <c>UPDATE</c>, for example) and returns the number of rows it changed.</summary>
    public static async Task<int> ExecuteAsync(
        string connectionString, string sql, params (string Name, object Value)[] parameters)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return await command.ExecuteNonQueryAsync();
    }

    /// <summary>Counts the rows of <paramref name="qualifiedTable"/> (for example <c>sample_seats.seats</c>).</summary>
    public static async Task<long> CountAsync(string connectionString, string qualifiedTable) =>
        await ScalarAsync<long>(connectionString, $"SELECT count(*) FROM {qualifiedTable}");
}
