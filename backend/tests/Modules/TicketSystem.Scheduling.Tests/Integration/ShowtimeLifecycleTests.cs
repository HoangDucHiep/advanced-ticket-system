using System.Net;

using TicketSystem.Testing;

namespace TicketSystem.Scheduling.Tests.Integration;

/// <summary>Edit, delete and open sale of a showtime (FR-22, FR-32, state-machines.md).</summary>
public sealed class ShowtimeLifecycleTests(ContainersFixture containers) : SchedulingTestBase(containers)
{
    /// <summary>A host with one manager, one room of six seats and one showtime that is not on sale.</summary>
    private sealed record Scenario(ApiFactory Api, HttpClient Client, Manager Manager, Guid Room, Guid Showtime)
        : IAsyncDisposable
    {
        public async ValueTask DisposeAsync() => await Api.DisposeAsync();
    }

    private async Task<Scenario> NotOnSaleShowtimeAsync()
    {
        var api = CreateApi();
        var client = api.CreateClient();
        var manager = NewManager(api);
        var movie = await CreateMovieAsync(api, client);
        var room = await CreateRoomAsync(client, manager, "Room 1", Seats(("Standard", 4), ("VIP", 2)));
        var showtime = await CreateShowtimeIdAsync(client, manager, movie, room, Tomorrow(api), PricesFor("Standard", "VIP"));
        return new Scenario(api, client, manager, room, showtime);
    }

    [Fact]
    public async Task Showtime_of_other_owner_returns_404()
    {
        await using var scenario = await NotOnSaleShowtimeAsync();
        var (api, client, _, _, showtime) = scenario;
        var stranger = NewManager(api);
        var url = $"/api/manager/showtimes/{showtime}";
        var body = new { startsAt = Tomorrow(api).AddHours(5), prices = PricesFor("Standard", "VIP") };

        var edit = await SendAsync(client, HttpMethod.Put, url, stranger.Token, body);
        var delete = await SendAsync(client, HttpMethod.Delete, url, stranger.Token);
        var open = await SendAsync(client, HttpMethod.Post, $"{url}/open-sale", stranger.Token);

        foreach (var response in new[] { edit, delete, open })
        {
            response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            (await CodeAsync(response)).ShouldBe("SHOWTIME_NOT_FOUND");
        }

        (await ScalarAsync<string>("SELECT status FROM scheduling.showtimes WHERE id = @id", ("id", showtime)))
            .ShouldBe("NotOnSale"); // nothing happened
        (await CountAsync("inventory.showtime_seats")).ShouldBe(6);
    }

    [Fact]
    public async Task EditShowtime_after_open_sale_returns_409()
    {
        await using var scenario = await NotOnSaleShowtimeAsync();
        var (api, client, manager, _, showtime) = scenario;
        var url = $"/api/manager/showtimes/{showtime}";
        (await SendAsync(client, HttpMethod.Post, $"{url}/open-sale", manager.Token)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var edit = await SendAsync(
            client,
            HttpMethod.Put,
            url,
            manager.Token,
            new { startsAt = Tomorrow(api).AddHours(5), prices = PricesFor("Standard", "VIP") });
        var delete = await SendAsync(client, HttpMethod.Delete, url, manager.Token);
        var openAgain = await SendAsync(client, HttpMethod.Post, $"{url}/open-sale", manager.Token);

        foreach (var response in new[] { edit, delete, openAgain })
        {
            response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
            (await CodeAsync(response)).ShouldBe("SHOWTIME_NOT_EDITABLE");
        }

        (await CountAsync("scheduling.showtimes")).ShouldBe(1);
        (await CountAsync("inventory.showtime_seats")).ShouldBe(6);
    }

    [Fact]
    public async Task OpenSale_moves_showtime_to_on_sale()
    {
        await using var scenario = await NotOnSaleShowtimeAsync();
        var (api, client, manager, _, showtime) = scenario;

        var response = await SendAsync(client, HttpMethod.Post, $"/api/manager/showtimes/{showtime}/open-sale", manager.Token);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadAsync(response);
        body.GetProperty("id").GetGuid().ShouldBe(showtime);
        body.GetProperty("status").GetString().ShouldBe("OnSale");
        (await ScalarAsync<string>("SELECT status FROM scheduling.showtimes WHERE id = @id", ("id", showtime))).ShouldBe("OnSale");
    }

    [Fact]
    public async Task OpenSale_after_the_showtime_started_returns_409()
    {
        await using var scenario = await NotOnSaleShowtimeAsync();
        var (api, client, manager, _, showtime) = scenario;
        api.Time.Advance(TimeSpan.FromDays(2));

        var response = await SendAsync(client, HttpMethod.Post, $"/api/manager/showtimes/{showtime}/open-sale", manager.Token);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await CodeAsync(response)).ShouldBe("SHOWTIME_STARTED");
    }

    [Fact]
    public async Task EditShowtime_before_open_sale_changes_the_time_and_the_prices()
    {
        await using var scenario = await NotOnSaleShowtimeAsync();
        var (api, client, manager, _, showtime) = scenario;
        var newStart = Tomorrow(api).AddHours(5);

        var response = await SendAsync(
            client,
            HttpMethod.Put,
            $"/api/manager/showtimes/{showtime}",
            manager.Token,
            new
            {
                startsAt = newStart,
                prices = new object[]
                {
                    new { seatType = "Standard", amount = 70_000 },
                    new { seatType = "VIP", amount = 200_000 },
                },
            });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadAsync(response)).GetProperty("seatCount").GetInt32().ShouldBe(6);
        (await ScalarAsync<DateTime>("SELECT starts_at FROM scheduling.showtimes WHERE id = @id", ("id", showtime)))
            .ShouldBe(newStart.UtcDateTime);
        (await ScalarAsync<long>(
            "SELECT amount FROM scheduling.ticket_prices WHERE showtime_id = @id AND seat_type = 'VIP'", ("id", showtime)))
            .ShouldBe(200_000);
        (await CountAsync("scheduling.ticket_prices", "showtime_id = @id", ("id", showtime))).ShouldBe(2);
    }

    [Fact]
    public async Task EditShowtime_without_a_price_for_every_seat_type_returns_422()
    {
        await using var scenario = await NotOnSaleShowtimeAsync();
        var (api, client, manager, _, showtime) = scenario;

        var response = await SendAsync(
            client,
            HttpMethod.Put,
            $"/api/manager/showtimes/{showtime}",
            manager.Token,
            new { startsAt = Tomorrow(api), prices = PricesFor("Standard") });

        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await CodeAsync(response)).ShouldBe("MISSING_PRICE");
        (await CountAsync("scheduling.ticket_prices", "showtime_id = @id", ("id", showtime))).ShouldBe(2); // unchanged
    }

    [Fact]
    public async Task EditShowtime_into_an_overlap_returns_409()
    {
        await using var scenario = await NotOnSaleShowtimeAsync();
        var (api, client, manager, room, showtime) = scenario;
        var movie = await CreateMovieAsync(api, client);
        await CreateShowtimeIdAsync(
            client, manager, movie, room, Tomorrow(api).AddHours(5), PricesFor("Standard", "VIP")); // 5h to 7h (+15 min)

        var response = await SendAsync(
            client,
            HttpMethod.Put,
            $"/api/manager/showtimes/{showtime}",
            manager.Token,
            new { startsAt = Tomorrow(api).AddHours(4), prices = PricesFor("Standard", "VIP") }); // 4h to 6h

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await CodeAsync(response)).ShouldBe("SHOWTIME_OVERLAP");
    }

    [Fact]
    public async Task DeleteShowtime_removes_the_showtime_its_prices_and_its_seats()
    {
        await using var scenario = await NotOnSaleShowtimeAsync();
        var (api, client, manager, _, showtime) = scenario;
        (await CountAsync("inventory.showtime_seats")).ShouldBe(6);

        var response = await SendAsync(client, HttpMethod.Delete, $"/api/manager/showtimes/{showtime}", manager.Token);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await CountAsync("scheduling.showtimes")).ShouldBe(0);
        (await CountAsync("scheduling.ticket_prices")).ShouldBe(0);
        (await CountAsync("inventory.showtime_seats")).ShouldBe(0);
    }
}
