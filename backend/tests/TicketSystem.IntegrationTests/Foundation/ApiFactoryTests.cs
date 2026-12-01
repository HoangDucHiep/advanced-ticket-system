using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using Microsoft.Extensions.DependencyInjection;

using Npgsql;

using Shouldly;

using TicketSystem.IdentityAccess.Contracts;
using TicketSystem.IntegrationTests.Auth;
using TicketSystem.Testing;

namespace TicketSystem.IntegrationTests.Foundation;

/// <summary>B18: the shared host factory and the token helper.</summary>
[Collection(ContainersCollection.Name)]
public sealed class ApiFactoryTests(ContainersFixture containers) : FoundationTestBase(containers)
{
    [Fact]
    public async Task ApiFactory_uses_container_config_and_fake_time()
    {
        await SeedSeatAsync("A1");
        await SeedSeatAsync("A2");
        await using var app = CreateApi();
        var client = app.CreateClient();
        var token = app.Tokens.For(Roles.Customer);

        // The host talks to the container: its data source points at the same server, port and database.
        var dataSource = new NpgsqlConnectionStringBuilder(
            app.Services.GetRequiredService<NpgsqlDataSource>().ConnectionString);
        var container = new NpgsqlConnectionStringBuilder(Containers.PostgresConnectionString);
        dataSource.Host.ShouldBe(container.Host);
        dataSource.Port.ShouldBe(container.Port);
        dataSource.Database.ShouldBe(container.Database);

        // The handler reads the clock of the factory: move it, and the stored time moves with it.
        var firstTime = new DateTimeOffset(2030, 1, 2, 3, 4, 5, TimeSpan.Zero);
        app.Time.SetUtcNow(firstTime);
        (await ClaimAsync(client, token, "A1")).StatusCode.ShouldBe(HttpStatusCode.OK);

        var secondTime = new DateTimeOffset(2031, 6, 7, 8, 9, 10, TimeSpan.Zero);
        app.Time.SetUtcNow(secondTime);
        var second = await ClaimAsync(client, token, "A2");
        second.StatusCode.ShouldBe(HttpStatusCode.OK);

        (await ClaimedAtAsync("A1")).ShouldBe(firstTime.UtcDateTime);
        (await ClaimedAtAsync("A2")).ShouldBe(secondTime.UtcDateTime);
        var body = JsonDocument.Parse(await second.Content.ReadAsStringAsync()).RootElement;
        body.GetProperty("claimedAt").GetDateTimeOffset().ShouldBe(secondTime);
    }

    [Fact]
    public async Task Token_helper_issues_token_per_role()
    {
        await using var app = new ApiFactory(ApiFactory.OfflinePostgres, ApiFactory.OfflineRedis)
            .WithApplicationPart(typeof(AuthProbeController).Assembly);
        var client = app.CreateClient();

        // Control: without a token the same endpoint answers 401, so a 200 below really comes from the token.
        (await client.GetAsync("/api/AuthProbe/me")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        Roles.All.Count.ShouldBe(4);
        foreach (var role in Roles.All)
        {
            var userId = Guid.CreateVersion7();
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/AuthProbe/me");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", app.Tokens.For(role, userId));

            var response = await client.SendAsync(request);

            response.StatusCode.ShouldBe(HttpStatusCode.OK, $"a {role} token must pass authentication");
            var me = await response.Content.ReadFromJsonAsync<MeResponse>();
            me.ShouldBe(new MeResponse(true, userId, role));
        }
    }

    private async Task<DateTime?> ClaimedAtAsync(string label) =>
        await ScalarAsync<DateTime>("SELECT claimed_at FROM sample_seats.seats WHERE label = @label", ("label", label));
}
