using Testcontainers.PostgreSql;
using Testcontainers.Redis;

using TicketSystem.Testing.Sample;

namespace TicketSystem.Testing;

/// <summary>
/// Real Postgres and Redis (Testcontainers, C-29), started ONCE per xUnit collection (B18): declare in the test assembly
/// <c>[CollectionDefinition(ContainersFixture.CollectionName)] class X : ICollectionFixture&lt;ContainersFixture&gt;</c> (xUnit only
/// finds definitions in the assembly that holds the tests), put the test classes in that collection and take this type
/// as a constructor argument. Every schema is migrated at
/// start; data is cleared between tests with <see cref="ResetAsync"/>, never by rebuilding the database.
/// </summary>
public sealed class ContainersFixture : IAsyncLifetime
{
    /// <summary>The collection name shared by all test classes that use the containers.</summary>
    public const string CollectionName = "Containers";

    private static int _startCount;

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
    private readonly RedisContainer _redis = new RedisBuilder("redis:7-alpine").Build();

    /// <summary>Gets how many times a fixture has started containers in this test process. One per collection.</summary>
    public static int StartCount => Volatile.Read(ref _startCount);

    /// <summary>Gets the Docker id of the Postgres container: equal ids mean the same container.</summary>
    public string PostgresContainerId => _postgres.Id;

    /// <summary>Gets the Docker id of the Redis container.</summary>
    public string RedisContainerId => _redis.Id;

    /// <summary>Gets the Npgsql connection string of the Postgres container.</summary>
    public string PostgresConnectionString => _postgres.GetConnectionString();

    /// <summary>Gets the StackExchange.Redis connection string of the Redis container.</summary>
    public string RedisConnectionString => _redis.GetConnectionString() + ",abortConnect=false";

    /// <inheritdoc />
    public async Task InitializeAsync()
    {
        Interlocked.Increment(ref _startCount);
        await Task.WhenAll(_postgres.StartAsync(), _redis.StartAsync());

        // Schemas are created once; a real module adds its own migrate call here when it gets its first migration.
        await SampleModules.MigrateAsync(PostgresConnectionString);
    }

    /// <inheritdoc />
    public async Task DisposeAsync()
    {
        await _postgres.DisposeAsync();
        await _redis.DisposeAsync();
    }

    /// <summary>Deletes all rows of every table but keeps schemas, tables and the migration history.</summary>
    public Task ResetAsync() => DatabaseReset.ResetAsync(PostgresConnectionString);
}
