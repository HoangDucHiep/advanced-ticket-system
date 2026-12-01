using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

using Serilog.Core;

using TicketSystem.IntegrationTests.Auth;
using TicketSystem.IntegrationTests.Web;

namespace TicketSystem.IntegrationTests.Observability;

/// <summary>
/// Boots the real host against the given Postgres / Redis connection strings (real or dead, see
/// <see cref="DependenciesFixture"/>). The host picks up <see cref="Sink"/> because it reads extra Serilog sinks
/// from DI; <see cref="WebProbeController"/> is loaded to produce a 400 problem+json.
/// </summary>
public sealed class ObservabilityFactory(string postgres, string redis) : WebApplicationFactory<Program>
{
    public CapturingSink Sink { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Postgres", postgres);
        builder.UseSetting("ConnectionStrings:Redis", redis);
        builder.UseSetting("Jwt:Issuer", TestJwt.Issuer);
        builder.UseSetting("Jwt:Audience", TestJwt.Audience);
        builder.UseSetting("Jwt:SigningKey", TestJwt.SigningKey);

        builder.ConfigureServices(services =>
        {
            services.AddSingleton<ILogEventSink>(Sink);
            services.AddControllers().AddApplicationPart(typeof(WebProbeController).Assembly);
        });
    }
}
