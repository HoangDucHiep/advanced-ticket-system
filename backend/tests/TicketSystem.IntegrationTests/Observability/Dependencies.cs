using System.Net;
using System.Net.Sockets;

using TicketSystem.Testing;

namespace TicketSystem.IntegrationTests.Observability;

/// <summary>
/// Connection strings of the shared containers (C-29), plus strings that point at a port nobody listens on. A "down"
/// dependency is simulated with the dead port instead of stopping a container: restarting a container changes its
/// mapped port, and from the point of view of the app both cases are the same: it cannot connect.
/// </summary>
public sealed class Dependencies(ContainersFixture containers)
{
    private static readonly int DeadPort = FindFreePort();

    public string Postgres => containers.PostgresConnectionString;

    public string Redis => containers.RedisConnectionString;

    public string DeadPostgres { get; } = $"Host=127.0.0.1;Port={DeadPort};Database=x;Username=x;Password=x;Timeout=2";

    public string DeadRedis { get; } = $"127.0.0.1:{DeadPort},abortConnect=false,connectTimeout=1000";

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
