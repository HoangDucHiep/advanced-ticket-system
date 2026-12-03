using System.Net;
using System.Text.Json;

using TicketSystem.IdentityAccess.Contracts;
using TicketSystem.Testing;

namespace TicketSystem.Scheduling.Tests.Integration;

/// <summary>What a viewer sees without logging in: the movie list and the showtimes of a movie (FR-11, FR-12, FR-34, BR-29).</summary>
public sealed class PublicReadTests(ContainersFixture containers) : SchedulingTestBase(containers)
{
    private sealed record Venue(ApiFactory Api, HttpClient Client, Manager Manager, Guid Room) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync() => await Api.DisposeAsync();
    }

    private async Task<Venue> VenueAsync()
    {
        var api = CreateApi();
        var client = api.CreateClient();
        var manager = NewManager(api);
        var room = await CreateRoomAsync(client, manager, "Room 1", Seats(("Standard", 4), ("VIP", 2)));
        return new Venue(api, client, manager, room);
    }

    /// <summary>Creates a showtime of the movie <paramref name="days"/> from now in its own room, and opens the sale when asked.</summary>
    private static async Task<Guid> ShowtimeAsync(Venue venue, Guid movie, double days, bool onSale, string room = "Room 1")
    {
        var roomId = room == "Room 1" ? venue.Room : await CreateRoomAsync(venue.Client, venue.Manager, room, Seats(("Standard", 2)));
        var prices = room == "Room 1" ? PricesFor("Standard", "VIP") : PricesFor("Standard");
        var startsAt = Tomorrow(venue.Api).AddDays(days - 1);
        var showtime = await CreateShowtimeIdAsync(venue.Client, venue.Manager, movie, roomId, startsAt, prices);
        if (onSale)
        {
            (await SendAsync(venue.Client, HttpMethod.Post, $"/api/manager/showtimes/{showtime}/open-sale", venue.Manager.Token))
                .EnsureSuccessStatusCode();
        }

        return showtime;
    }

    private static async Task<JsonElement> GetAsync(Venue venue, string url)
    {
        var response = await SendAsync(venue.Client, HttpMethod.Get, url, token: null);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return await ReadAsync(response);
    }

    [Fact]
    public async Task Movies_lists_only_movies_with_onsale_future_showtime()
    {
        await using var venue = await VenueAsync();
        var (api, client, _, _) = venue;
        var onSale = await CreateMovieAsync(api, client);
        var notOnSale = await CreateMovieAsync(api, client);
        var cancelled = await CreateMovieAsync(api, client);
        var started = await CreateMovieAsync(api, client);
        await CreateMovieAsync(api, client); // a movie without any showtime

        var expectedNext = Tomorrow(api).AddDays(4);
        await ShowtimeAsync(venue, onSale, days: 5, onSale: true, room: "Room 2");
        await ShowtimeAsync(venue, onSale, days: 9, onSale: true, room: "Room 3"); // a later one does not move nextShowtimeAt
        await ShowtimeAsync(venue, notOnSale, days: 6, onSale: false, room: "Room 4");
        var cancelledShowtime = await ShowtimeAsync(venue, cancelled, days: 7, onSale: true, room: "Room 5");
        await TestSql.ExecuteAsync(
            Containers.PostgresConnectionString,
            "UPDATE scheduling.showtimes SET status = 'Cancelled', cancelled_at = now() WHERE id = @id",
            ("id", cancelledShowtime));
        await ShowtimeAsync(venue, started, days: 1, onSale: true, room: "Room 6");
        api.Time.Advance(TimeSpan.FromHours(30)); // the showtime of "started" has begun; the others have not

        var list = await GetAsync(venue, "/api/movies");

        var items = list.GetProperty("items").EnumerateArray().ToList();
        items.Count.ShouldBe(1);
        items[0].GetProperty("id").GetGuid().ShouldBe(onSale);
        items[0].GetProperty("title").GetString().ShouldBe("A movie");
        items[0].GetProperty("durationMinutes").GetInt32().ShouldBe(120);
        items[0].GetProperty("nextShowtimeAt").GetDateTimeOffset().ShouldBe(expectedNext);
        list.GetProperty("totalCount").GetInt32().ShouldBe(1);
    }

    [Fact]
    public async Task Movies_are_paged_soonest_first()
    {
        await using var venue = await VenueAsync();
        var (api, client, _, _) = venue;
        var third = await CreateMovieAsync(api, client);
        var first = await CreateMovieAsync(api, client);
        var second = await CreateMovieAsync(api, client);
        await ShowtimeAsync(venue, third, days: 4, onSale: true, room: "Room 2");
        await ShowtimeAsync(venue, first, days: 2, onSale: true, room: "Room 3");
        await ShowtimeAsync(venue, second, days: 3, onSale: true, room: "Room 4");
        await ShowtimeAsync(venue, second, days: 8, onSale: true, room: "Room 5"); // a movie with two showtimes is listed once

        var page1 = await GetAsync(venue, "/api/movies?page=1&pageSize=2");
        var page2 = await GetAsync(venue, "/api/movies?page=2&pageSize=2");
        var beyond = await GetAsync(venue, "/api/movies?page=3&pageSize=2");

        page1.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()).ShouldBe([first, second]);
        page2.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()).ShouldBe([third]);
        beyond.GetProperty("items").GetArrayLength().ShouldBe(0);
        foreach (var page in new[] { page1, page2, beyond })
        {
            page.GetProperty("totalCount").GetInt32().ShouldBe(3);
            page.GetProperty("pageSize").GetInt32().ShouldBe(2);
        }

        page2.GetProperty("page").GetInt32().ShouldBe(2);
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=51")]
    [InlineData("page=abc")]
    public async Task Movies_with_bad_paging_returns_400(string query)
    {
        await using var venue = await VenueAsync();

        var response = await SendAsync(venue.Client, HttpMethod.Get, $"/api/movies?{query}", token: null);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task MovieShowtimes_lists_onsale_future_showtimes_by_time_with_room_and_prices()
    {
        await using var venue = await VenueAsync();
        var (api, client, _, _) = venue;
        var movie = await CreateMovieAsync(api, client);
        var other = await CreateMovieAsync(api, client);
        var later = await ShowtimeAsync(venue, movie, days: 3, onSale: true);
        var sooner = await ShowtimeAsync(venue, movie, days: 2, onSale: true, room: "Room 2");
        await ShowtimeAsync(venue, movie, days: 4, onSale: false, room: "Room 3");
        await ShowtimeAsync(venue, other, days: 2, onSale: true, room: "Room 4");

        var result = await GetAsync(venue, $"/api/movies/{movie}/showtimes");

        result.GetProperty("movie").GetProperty("id").GetGuid().ShouldBe(movie);
        result.GetProperty("movie").GetProperty("title").GetString().ShouldBe("A movie");
        var showtimes = result.GetProperty("showtimes").EnumerateArray().ToList();
        showtimes.Select(showtime => showtime.GetProperty("id").GetGuid()).ShouldBe([sooner, later]);
        showtimes[0].GetProperty("roomName").GetString().ShouldBe("Room 2");
        showtimes[0].GetProperty("startsAt").GetDateTimeOffset().ShouldBe(Tomorrow(api).AddDays(1));
        showtimes[0].GetProperty("endsAt").GetDateTimeOffset().ShouldBe(Tomorrow(api).AddDays(1).AddMinutes(120));
        showtimes[0].GetProperty("prices").EnumerateArray()
            .Select(price => price.GetProperty("seatType").GetString()).ShouldBe(["Standard"]);
        showtimes[1].GetProperty("roomName").GetString().ShouldBe("Room 1");
        showtimes[1].GetProperty("prices").EnumerateArray()
            .Select(price => (price.GetProperty("seatType").GetString(), price.GetProperty("amount").GetInt64()))
            .ShouldBe([("Standard", 90_000L), ("VIP", 90_000L)]);
    }

    [Fact]
    public async Task MovieShowtimes_of_movie_without_onsale_showtime_is_an_empty_list()
    {
        await using var venue = await VenueAsync();
        var movie = await CreateMovieAsync(venue.Api, venue.Client);
        await ShowtimeAsync(venue, movie, days: 2, onSale: false);

        var result = await GetAsync(venue, $"/api/movies/{movie}/showtimes");

        result.GetProperty("movie").GetProperty("id").GetGuid().ShouldBe(movie);
        result.GetProperty("showtimes").GetArrayLength().ShouldBe(0);
    }

    [Fact]
    public async Task MovieShowtimes_of_unknown_movie_returns_404()
    {
        await using var venue = await VenueAsync();

        var response = await SendAsync(venue.Client, HttpMethod.Get, $"/api/movies/{Guid.NewGuid()}/showtimes", token: null);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await CodeAsync(response)).ShouldBe("MOVIE_NOT_FOUND");
    }
}
