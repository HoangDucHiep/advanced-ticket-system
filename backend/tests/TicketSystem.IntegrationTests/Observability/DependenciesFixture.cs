using System.Net;
using System.Net.Sockets;

using Testcontainers.PostgreSql;
using Testcontainers.Redis;

namespace TicketSystem.IntegrationTests.Observability;

/// <summary>
/// Real Postgres and Redis (Testcontainers, C-29), plus connection strings that point at a port nobody listens
/// on. A "down" dependency is simulated with the dead port instead of stopping a container: restarting a container
/// changes its mapped port, and from the app's point of view both cases are the same — it cannot connect.
/// </summary>
public sealed class DependenciesFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
    private readonly RedisContainer _redis = new RedisBuilder("redis:7-alpine").Build();

    public string Postgres => _postgres.GetConnectionString();

    public string Redis => _redis.GetConnectionString() + ",abortConnect=false";

    public string DeadPostgres { get; } = $"Host=127.0.0.1;Port={DeadPort};Database=x;Username=x;Password=x;Timeout=2";

    public string DeadRedis { get; } = $"127.0.0.1:{DeadPort},abortConnect=false,connectTimeout=1000";

    private static int DeadPort { get; } = FindFreePort();

    public Task InitializeAsync() => Task.WhenAll(_postgres.StartAsync(), _redis.StartAsync());

    public async Task DisposeAsync()
    {
        await _postgres.DisposeAsync();
        await _redis.DisposeAsync();
    }

    /// <summary>Binds port 0 to let the OS pick a free port, then releases it so nothing listens there.</summary>
    private static int FindFreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }
}
