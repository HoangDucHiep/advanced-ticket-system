using System.Net;

using TicketSystem.IdentityAccess.Contracts;
using TicketSystem.Testing;

namespace TicketSystem.Scheduling.Tests.Integration;

/// <summary>The role policy of every Scheduling endpoint (B16): no token is 401, the wrong role is 403.</summary>
public sealed class AuthorizationTests(ContainersFixture containers) : SchedulingTestBase(containers)
{
    private static readonly Guid SomeId = Guid.Parse("0197a000-0000-7000-8000-000000000001");

    public static TheoryData<string, string, string> ManagerRoutes => new()
    {
        { "POST", "/api/manager/rooms", Roles.TheaterManager },
        { "GET", "/api/manager/rooms", Roles.TheaterManager },
        { "PUT", $"/api/manager/rooms/{SomeId}/seats", Roles.TheaterManager },
        { "POST", "/api/manager/showtimes", Roles.TheaterManager },
        { "PUT", $"/api/manager/showtimes/{SomeId}", Roles.TheaterManager },
        { "DELETE", $"/api/manager/showtimes/{SomeId}", Roles.TheaterManager },
        { "POST", $"/api/manager/showtimes/{SomeId}/open-sale", Roles.TheaterManager },
        { "POST", "/api/admin/movies", Roles.Administrator },
        { "PUT", $"/api/admin/movies/{SomeId}", Roles.Administrator },
    };

    [Theory]
    [MemberData(nameof(ManagerRoutes))]
    public async Task Without_a_token_the_route_returns_401(string method, string url, string requiredRole)
    {
        await using var api = CreateApi();
        var client = api.CreateClient();

        var response = await SendAsync(client, new HttpMethod(method), url, token: null, new { });

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized, requiredRole);
    }

    [Theory]
    [MemberData(nameof(ManagerRoutes))]
    public async Task With_a_customer_token_the_route_returns_403(string method, string url, string requiredRole)
    {
        await using var api = CreateApi();
        var client = api.CreateClient();

        var response = await SendAsync(client, new HttpMethod(method), url, api.Tokens.For(Roles.Customer), new { });

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden, requiredRole);
    }

    [Fact]
    public async Task A_theater_manager_cannot_write_the_movie_catalog()
    {
        await using var api = CreateApi();
        var client = api.CreateClient();

        var response = await SendAsync(
            client,
            HttpMethod.Post,
            "/api/admin/movies",
            api.Tokens.For(Roles.TheaterManager),
            new { title = "Heat", durationMinutes = 170 });

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await CountAsync("scheduling.movies")).ShouldBe(0);
    }
}
