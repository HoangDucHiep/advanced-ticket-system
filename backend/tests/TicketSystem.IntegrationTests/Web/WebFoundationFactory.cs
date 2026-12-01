using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

using TicketSystem.IntegrationTests.Auth;

namespace TicketSystem.IntegrationTests.Web;

/// <summary>
/// Boots the real host (<c>Program</c>) and adds <see cref="WebProbeController"/>, which exists only in this
/// test assembly. Nothing connects to Postgres or Redis: the connection strings are placeholders that the host
/// requires at startup, and no test here touches the database or <c>/health</c>. M0-08 replaces this with the
/// shared <c>ApiFactory</c>.
/// </summary>
public sealed class WebFoundationFactory : WebApplicationFactory<Program>
{
    public string EnvironmentName { get; init; } = "Development";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(EnvironmentName);
        builder.UseSetting("ConnectionStrings:Postgres", "Host=localhost;Database=unused;Username=unused;Password=unused");
        builder.UseSetting("ConnectionStrings:Redis", "localhost:6379,abortConnect=false");
        builder.UseSetting("Jwt:Issuer", TestJwt.Issuer);
        builder.UseSetting("Jwt:Audience", TestJwt.Audience);
        builder.UseSetting("Jwt:SigningKey", TestJwt.SigningKey);

        builder.ConfigureServices(services => services
            .AddControllers()
            .AddApplicationPart(typeof(WebProbeController).Assembly));
    }
}
