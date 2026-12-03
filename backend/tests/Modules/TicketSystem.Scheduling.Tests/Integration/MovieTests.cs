using System.Net;

using TicketSystem.IdentityAccess.Contracts;
using TicketSystem.Testing;

namespace TicketSystem.Scheduling.Tests.Integration;

/// <summary>The movie catalog, written by administrators only (FR-28, BR-32).</summary>
public sealed class MovieTests(ContainersFixture containers) : SchedulingTestBase(containers)
{
    [Fact]
    public async Task CreateMovie_as_administrator_returns_201()
    {
        await using var api = CreateApi();
        var client = api.CreateClient();

        var response = await SendAsync(
            client,
            HttpMethod.Post,
            "/api/admin/movies",
            api.Tokens.For(Roles.Administrator),
            new { title = "Heat", description = "Cops and robbers.", durationMinutes = 170 });

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var body = await ReadAsync(response);
        body.GetProperty("title").GetString().ShouldBe("Heat");
        body.GetProperty("durationMinutes").GetInt32().ShouldBe(170);
        (await ScalarAsync<string>("SELECT description FROM scheduling.movies WHERE id = @id", ("id", body.GetProperty("id").GetGuid())))
            .ShouldBe("Cops and robbers.");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task CreateMovie_with_a_duration_that_is_not_positive_returns_400(int durationMinutes)
    {
        await using var api = CreateApi();
        var client = api.CreateClient();

        var response = await SendAsync(
            client, HttpMethod.Post, "/api/admin/movies", api.Tokens.For(Roles.Administrator), new { title = "Heat", durationMinutes });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await CountAsync("scheduling.movies")).ShouldBe(0);
    }

    [Fact]
    public async Task UpdateMovie_replaces_the_details()
    {
        await using var api = CreateApi();
        var client = api.CreateClient();
        var movie = await CreateMovieAsync(api, client);

        var response = await SendAsync(
            client,
            HttpMethod.Put,
            $"/api/admin/movies/{movie}",
            api.Tokens.For(Roles.Administrator),
            new { title = "Renamed", durationMinutes = 95 });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ScalarAsync<string>("SELECT title FROM scheduling.movies WHERE id = @id", ("id", movie))).ShouldBe("Renamed");
        (await ScalarAsync<int>("SELECT duration_minutes FROM scheduling.movies WHERE id = @id", ("id", movie))).ShouldBe(95);
    }

    [Fact]
    public async Task UpdateMovie_of_unknown_id_returns_404()
    {
        await using var api = CreateApi();
        var client = api.CreateClient();

        var response = await SendAsync(
            client,
            HttpMethod.Put,
            $"/api/admin/movies/{Guid.CreateVersion7()}",
            api.Tokens.For(Roles.Administrator),
            new { title = "Renamed", durationMinutes = 95 });

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await CodeAsync(response)).ShouldBe("MOVIE_NOT_FOUND");
    }
}
