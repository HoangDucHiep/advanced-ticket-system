using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using TicketSystem.IdentityAccess.Contracts;

namespace TicketSystem.IntegrationTests.Auth;

/// <summary>
/// Boots the real host with test JWT settings, <see cref="FakeUserRoleProvider"/> in place of the Identity module's
/// role contract, and <see cref="AuthProbeController"/>. Nothing connects to Postgres or Redis. Pass
/// <paramref name="jwtOverrides"/> to break a setting (key "Jwt:Issuer" and so on) and prove the host refuses to start.
/// </summary>
public sealed class AuthFactory(IReadOnlyDictionary<string, string>? jwtOverrides = null) : WebApplicationFactory<Program>
{
    public FakeUserRoleProvider RoleProvider { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Postgres", "Host=localhost;Database=unused;Username=unused;Password=unused");
        builder.UseSetting("ConnectionStrings:Redis", "localhost:6379,abortConnect=false");

        var jwt = new Dictionary<string, string>
        {
            ["Jwt:Issuer"] = TestJwt.Issuer,
            ["Jwt:Audience"] = TestJwt.Audience,
            ["Jwt:SigningKey"] = TestJwt.SigningKey,
        };
        foreach (var (key, value) in jwtOverrides ?? new Dictionary<string, string>())
        {
            jwt[key] = value;
        }

        foreach (var (key, value) in jwt)
        {
            builder.UseSetting(key, value);
        }

        // ConfigureTestServices runs after the host's own registrations, so the fake replaces the module's default.
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IUserRoleProvider>(RoleProvider);
            services.AddControllers().AddApplicationPart(typeof(AuthProbeController).Assembly);
        });
    }
}
