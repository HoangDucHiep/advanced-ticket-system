using Microsoft.Extensions.DependencyInjection;

using Npgsql;

using Testcontainers.PostgreSql;

using TicketSystem.Shared.Infrastructure.Persistence;
using TicketSystem.Shared.Infrastructure.Persistence.Dapper;

namespace TicketSystem.IntegrationTests.Persistence;

/// <summary>An empty PostgreSQL (no init script) migrated through the real migration path.</summary>
public sealed class SampleDatabaseFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public ServiceProvider Services { get; private set; } = null!;

    public string ConnectionString => _container.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        DapperTypeHandlers.Register(typeof(SampleOrderId).Assembly);

        var services = new ServiceCollection();
        services.AddUnitOfWork(ConnectionString);
        services.AddModuleDbContext<SampleDbContext>("sample");
        Services = services.BuildServiceProvider();

        await ModuleMigrator.MigrateAsync<SampleDbContext>(Services, "sample");
    }

    public async Task DisposeAsync()
    {
        await Services.DisposeAsync();
        await _container.DisposeAsync();
    }

    /// <summary>Runs a query on a separate connection, so it only sees committed data.</summary>
    public async Task<T?> ScalarAsync<T>(string sql, params (string Name, object Value)[] parameters)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        var result = await command.ExecuteScalarAsync();
        return result is null or DBNull ? default : (T)result;
    }

    public Task<string?> DataTypeAsync(string schema, string table, string column) =>
        ScalarAsync<string>(
            "SELECT data_type FROM information_schema.columns WHERE table_schema = @s AND table_name = @t AND column_name = @c",
            ("s", schema), ("t", table), ("c", column));

    public async Task<List<string>> ColumnsAsync(string schema, string table)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            "SELECT column_name FROM information_schema.columns WHERE table_schema = @s AND table_name = @t ORDER BY ordinal_position",
            connection);
        command.Parameters.AddWithValue("s", schema);
        command.Parameters.AddWithValue("t", table);
        var names = new List<string>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            names.Add(reader.GetString(0));
        }

        return names;
    }
}
