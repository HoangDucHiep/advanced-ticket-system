using System.Net;
using System.Text.Json;

using TicketSystem.IdentityAccess.Contracts;
using TicketSystem.Testing;

namespace TicketSystem.Scheduling.Tests.Integration;

/// <summary>The list of the showtimes of a theater manager, with filters (FR-32).</summary>
public sealed class ManagerShowtimeListTests(ContainersFixture containers) : SchedulingTestBase(containers)
{
    private sealed record Scene(
        ApiFactory Api, HttpClient Client, Manager Manager, Guid Movie, Guid NotOnSale, Guid OnSale, Guid Cancelled)
        : IAsyncDisposable
    {
        public async ValueTask DisposeAsync() => await Api.DisposeAsync();
    }

    /// <summary>One manager with three showtimes on three days: not on sale, on sale, cancelled; and a stranger with one.</summary>
    private async Task<Scene> SceneAsync()
    {
        var api = CreateApi();
        var client = api.CreateClient();
        var manager = NewManager(api);
        var movie = await CreateMovieAsync(api, client);
        var room = await CreateRoomAsync(client, manager, "Room 1", Seats(("Standard", 4)));
        var notOnSale = await CreateShowtimeIdAsync(client, manager, movie, room, Tomorrow(api), PricesFor("Standard"));
        var onSale = await CreateShowtimeIdAsync(client, manager, movie, room, Tomorrow(api).AddDays(1), PricesFor("Standard"));
        var cancelled = await CreateShowtimeIdAsync(client, manager, movie, room, Tomorrow(api).AddDays(2), PricesFor("Standard"));
        (await SendAsync(client, HttpMethod.Post, $"/api/manager/showtimes/{onSale}/open-sale", manager.Token)).EnsureSuccessStatusCode();
        await TestSql.ExecuteAsync(
            Containers.PostgresConnectionString,
            "UPDATE scheduling.showtimes SET status = 'Cancelled', cancelled_at = now() WHERE id = @id",
            ("id", cancelled));

        var stranger = NewManager(api);
        var strangerRoom = await CreateRoomAsync(client, stranger, "Room 1", Seats(("Standard", 4)));
        await CreateShowtimeIdAsync(client, stranger, movie, strangerRoom, Tomorrow(api), PricesFor("Standard"));
        return new Scene(api, client, manager, movie, notOnSale, onSale, cancelled);
    }

    private static async Task<JsonElement> ListAsync(Scene scene, string query = "")
    {
        var response = await SendAsync(scene.Client, HttpMethod.Get, $"/api/manager/showtimes{query}", scene.Manager.Token);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return await ReadAsync(response);
    }

    private static Guid[] Ids(JsonElement list) =>
        [.. list.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetGuid())];

    [Fact]
    public async Task ManagerShowtimes_lists_only_own_showtimes_by_start_time()
    {
        await using var scene = await SceneAsync();

        var list = await ListAsync(scene);

        Ids(list).ShouldBe([scene.NotOnSale, scene.OnSale, scene.Cancelled]);
        list.GetProperty("totalCount").GetInt32().ShouldBe(3);
        var first = list.GetProperty("items")[0];
        first.GetProperty("movieId").GetGuid().ShouldBe(scene.Movie);
        first.GetProperty("movieTitle").GetString().ShouldBe("A movie");
        first.GetProperty("roomName").GetString().ShouldBe("Room 1");
        first.GetProperty("status").GetString().ShouldBe("NotOnSale");
        first.GetProperty("startsAt").GetDateTimeOffset().ShouldBe(Tomorrow(scene.Api));
    }

    [Fact]
    public async Task ManagerShowtimes_filters_by_status()
    {
        await using var scene = await SceneAsync();

        Ids(await ListAsync(scene, "?status=OnSale")).ShouldBe([scene.OnSale]);
        Ids(await ListAsync(scene, "?status=Cancelled")).ShouldBe([scene.Cancelled]);
        Ids(await ListAsync(scene, "?status=NotOnSale")).ShouldBe([scene.NotOnSale]);
    }

    [Fact]
    public async Task ManagerShowtimes_filters_by_start_range_from_inclusive_to_exclusive()
    {
        await using var scene = await SceneAsync();
        var second = Uri.EscapeDataString(Tomorrow(scene.Api).AddDays(1).ToString("O"));
        var third = Uri.EscapeDataString(Tomorrow(scene.Api).AddDays(2).ToString("O"));

        Ids(await ListAsync(scene, $"?from={second}")).ShouldBe([scene.OnSale, scene.Cancelled]);
        Ids(await ListAsync(scene, $"?to={third}")).ShouldBe([scene.NotOnSale, scene.OnSale]);
        Ids(await ListAsync(scene, $"?from={second}&to={third}")).ShouldBe([scene.OnSale]);
    }

    [Fact]
    public async Task ManagerShowtimes_are_paged()
    {
        await using var scene = await SceneAsync();

        var page1 = await ListAsync(scene, "?page=1&pageSize=2");
        var page2 = await ListAsync(scene, "?page=2&pageSize=2");

        Ids(page1).ShouldBe([scene.NotOnSale, scene.OnSale]);
        Ids(page2).ShouldBe([scene.Cancelled]);
        page1.GetProperty("totalCount").GetInt32().ShouldBe(3);
        page2.GetProperty("totalCount").GetInt32().ShouldBe(3);
    }

    [Theory]
    [InlineData("status=Sold")]
    [InlineData("status=onsale")]
    [InlineData("from=not-a-date")]
    [InlineData("pageSize=0")]
    public async Task ManagerShowtimes_with_bad_filter_returns_400(string query)
    {
        await using var scene = await SceneAsync();

        var response = await SendAsync(scene.Client, HttpMethod.Get, $"/api/manager/showtimes?{query}", scene.Manager.Token);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ManagerShowtimes_requires_a_theater_manager()
    {
        await using var scene = await SceneAsync();

        (await SendAsync(scene.Client, HttpMethod.Get, "/api/manager/showtimes", token: null))
            .StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await SendAsync(scene.Client, HttpMethod.Get, "/api/manager/showtimes", scene.Api.Tokens.For(Roles.Customer)))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }
}
