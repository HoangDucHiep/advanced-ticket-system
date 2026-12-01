using TicketSystem.Testing;

namespace TicketSystem.IntegrationTests.Web;

/// <summary>
/// The shared <see cref="ApiFactory"/> without containers (no test here touches the database or <c>/health</c>) plus
/// <see cref="WebProbeController"/>, which exists only in this test assembly.
/// </summary>
public sealed class WebFoundationFactory : ApiFactory
{
    public WebFoundationFactory()
        : base(OfflinePostgres, OfflineRedis)
    {
        UseSystemClock = true; // TimeProvider_is_registered checks the production registration
        WithApplicationPart(typeof(WebProbeController).Assembly);
    }
}
