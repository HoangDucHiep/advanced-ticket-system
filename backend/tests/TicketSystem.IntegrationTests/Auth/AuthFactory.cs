using TicketSystem.Testing;

namespace TicketSystem.IntegrationTests.Auth;

/// <summary>
/// The shared <see cref="ApiFactory"/> without containers (nothing here touches Postgres or Redis) plus
/// <see cref="AuthProbeController"/>. Pass <paramref name="jwtOverrides"/> to break a setting (key "Jwt:Issuer" and so
/// on) and prove the host refuses to start.
/// </summary>
public sealed class AuthFactory : ApiFactory
{
    public AuthFactory(IReadOnlyDictionary<string, string>? jwtOverrides = null)
        : base(OfflinePostgres, OfflineRedis)
    {
        Settings = jwtOverrides ?? new Dictionary<string, string>();
        WithApplicationPart(typeof(AuthProbeController).Assembly);
    }
}
