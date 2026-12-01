using TicketSystem.IntegrationTests.Web;
using TicketSystem.Testing;

namespace TicketSystem.IntegrationTests.Observability;

/// <summary>
/// The shared <see cref="ApiFactory"/> against the given Postgres / Redis connection strings (real or dead, see
/// <see cref="Dependencies"/>), plus <see cref="WebProbeController"/> to produce a 400 problem+json. The captured logs
/// are <see cref="ApiFactory.Sink"/>.
/// </summary>
public sealed class ObservabilityFactory : ApiFactory
{
    public ObservabilityFactory(string postgres, string redis)
        : base(postgres, redis) =>
        WithApplicationPart(typeof(WebProbeController).Assembly);
}
