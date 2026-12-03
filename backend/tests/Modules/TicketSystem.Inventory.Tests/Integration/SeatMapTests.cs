using System.Net;
using System.Text.Json;

using TicketSystem.Testing;

namespace TicketSystem.Inventory.Tests.Integration;

/// <summary>The seat map of a showtime for any viewer (FR-13, FR-34, BR-11, ADR-0015).</summary>
public sealed class SeatMapTests(ContainersFixture containers) : InventoryTestBase(containers)
{
    private static string Url(Guid showtime) => $"/api/showtimes/{showtime}/seats";

    private static JsonElement Seat(JsonElement map, string label) =>
        map.GetProperty("seats").EnumerateArray().Single(seat => seat.GetProperty("label").GetString() == label);

    [Fact]
    public async Task SeatMap_returns_layout_prices_and_counts_to_an_anonymous_viewer()
    {
        await using var scenario = await ShowtimeAsync();
        var (api, client, _, showtime) = scenario;

        var response = await SendAsync(client, HttpMethod.Get, Url(showtime), token: null);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var map = await ReadAsync(response);
        map.GetProperty("showtimeId").GetGuid().ShouldBe(showtime);
        map.GetProperty("startsAt").GetDateTimeOffset().ShouldBe(Tomorrow(api));
        map.GetProperty("asOf").GetDateTimeOffset().ShouldBe(api.Time.GetUtcNow());
        map.GetProperty("availableSeatCount").GetInt32().ShouldBe(6);
        map.GetProperty("seats").GetArrayLength().ShouldBe(6);

        var a1 = Seat(map, "A1");
        a1.GetProperty("id").GetGuid().ShouldBe(await SeatAsync(showtime, "A1"));
        a1.GetProperty("row").GetString().ShouldBe("A");
        a1.GetProperty("number").GetInt32().ShouldBe(1);
        a1.GetProperty("seatType").GetString().ShouldBe("Standard");
        a1.GetProperty("price").GetInt64().ShouldBe(90_000);
        a1.GetProperty("status").GetString().ShouldBe("Available");
        Seat(map, "B2").GetProperty("price").GetInt64().ShouldBe(150_000);
        map.GetProperty("seats").EnumerateArray().Select(seat => seat.GetProperty("label").GetString())
            .ShouldBe(["A1", "A2", "A3", "A4", "B1", "B2"]);
    }

    [Fact]
    public async Task SeatMap_not_on_sale_returns_404()
    {
        await using var scenario = await ShowtimeAsync(onSale: false);

        var response = await SendAsync(scenario.Client, HttpMethod.Get, Url(scenario.Showtime), token: null);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await CodeAsync(response)).ShouldBe("SHOWTIME_NOT_FOUND");
    }

    [Fact]
    public async Task SeatMap_unknown_showtime_returns_404()
    {
        await using var scenario = await ShowtimeAsync();

        var response = await SendAsync(scenario.Client, HttpMethod.Get, Url(Guid.NewGuid()), token: null);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await CodeAsync(response)).ShouldBe("SHOWTIME_NOT_FOUND");
    }

    [Fact]
    public async Task SeatMap_cancelled_showtime_returns_404()
    {
        await using var scenario = await ShowtimeAsync();
        await TestSql.ExecuteAsync(
            Containers.PostgresConnectionString,
            "UPDATE scheduling.showtimes SET status = 'Cancelled', cancelled_at = now() WHERE id = @id",
            ("id", scenario.Showtime));

        var response = await SendAsync(scenario.Client, HttpMethod.Get, Url(scenario.Showtime), token: null);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task SeatMap_started_showtime_returns_404()
    {
        await using var scenario = await ShowtimeAsync();
        (await SendAsync(scenario.Client, HttpMethod.Get, Url(scenario.Showtime), token: null))
            .StatusCode.ShouldBe(HttpStatusCode.OK);

        scenario.Api.Time.Advance(TimeSpan.FromDays(1)); // the start of the showtime is "tomorrow, on the minute"

        var response = await SendAsync(scenario.Client, HttpMethod.Get, Url(scenario.Showtime), token: null);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task SeatMap_distinguishes_held_and_sold()
    {
        await using var scenario = await ShowtimeAsync();
        var (api, client, _, showtime) = scenario;
        await HoldAsync(await SeatAsync(showtime, "A1"), api.Time.GetUtcNow().AddMinutes(10));
        await SellAsync(await SeatAsync(showtime, "A2"));

        var map = await ReadAsync(await SendAsync(client, HttpMethod.Get, Url(showtime), token: null));

        Seat(map, "A1").GetProperty("status").GetString().ShouldBe("Held");
        Seat(map, "A2").GetProperty("status").GetString().ShouldBe("Sold");
        Seat(map, "A3").GetProperty("status").GetString().ShouldBe("Available");
        map.GetProperty("availableSeatCount").GetInt32().ShouldBe(4);
        foreach (var seat in map.GetProperty("seats").EnumerateArray())
        {
            seat.TryGetProperty("heldUntil", out _).ShouldBeFalse(); // the hold time of someone else is not for the viewer
            seat.TryGetProperty("holdId", out _).ShouldBeFalse();
        }
    }

    [Fact]
    public async Task SeatMap_expired_hold_shows_available()
    {
        await using var scenario = await ShowtimeAsync();
        var (api, client, _, showtime) = scenario;
        await HoldAsync(await SeatAsync(showtime, "A1"), api.Time.GetUtcNow().AddMinutes(-1));
        await HoldAsync(await SeatAsync(showtime, "A2"), api.Time.GetUtcNow().AddMinutes(5));

        var map = await ReadAsync(await SendAsync(client, HttpMethod.Get, Url(showtime), token: null));

        Seat(map, "A1").GetProperty("status").GetString().ShouldBe("Available");
        Seat(map, "A2").GetProperty("status").GetString().ShouldBe("Held");
        map.GetProperty("availableSeatCount").GetInt32().ShouldBe(5); // everything but A2, which is held for five more minutes
    }

    [Fact]
    public async Task SeatMap_hides_blocked_seats()
    {
        await using var scenario = await ShowtimeAsync();
        var (_, client, _, showtime) = scenario;
        await SetStatusAsync(await SeatAsync(showtime, "B1"), "Blocked");

        var map = await ReadAsync(await SendAsync(client, HttpMethod.Get, Url(showtime), token: null));

        map.GetProperty("seats").GetArrayLength().ShouldBe(5);
        map.GetProperty("seats").EnumerateArray().Select(seat => seat.GetProperty("label").GetString())
            .ShouldNotContain("B1");
        map.GetProperty("availableSeatCount").GetInt32().ShouldBe(5);
    }
}
