using System.Net;

using TicketSystem.IdentityAccess.Contracts;
using TicketSystem.Testing;

namespace TicketSystem.Inventory.Tests.Integration;

/// <summary>The four counts of a showtime for its owner (FR-23, R2, FR-32).</summary>
public sealed class AvailabilityTests(ContainersFixture containers) : InventoryTestBase(containers)
{
    private static string Url(Guid showtime) => $"/api/manager/showtimes/{showtime}/availability";

    [Fact]
    public async Task Availability_sums_to_room_seat_count()
    {
        await using var scenario = await ShowtimeAsync();
        var (api, client, manager, showtime) = scenario;
        await HoldAsync(await SeatAsync(showtime, "A1"), api.Time.GetUtcNow().AddMinutes(10)); // held
        await HoldAsync(await SeatAsync(showtime, "A2"), api.Time.GetUtcNow().AddMinutes(-1)); // expired: counts as available
        await SellAsync(await SeatAsync(showtime, "A3"));
        await SellAsync(await SeatAsync(showtime, "A4"));
        await SetStatusAsync(await SeatAsync(showtime, "B1"), "Blocked");

        var response = await SendAsync(client, HttpMethod.Get, Url(showtime), manager.Token);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var counts = await ReadAsync(response);
        counts.GetProperty("roomSeatCount").GetInt32().ShouldBe(6);
        counts.GetProperty("available").GetInt32().ShouldBe(2); // A2 (expired hold) and B2
        counts.GetProperty("held").GetInt32().ShouldBe(1);
        counts.GetProperty("sold").GetInt32().ShouldBe(2);
        counts.GetProperty("blocked").GetInt32().ShouldBe(1);
        (counts.GetProperty("available").GetInt32() + counts.GetProperty("held").GetInt32()
            + counts.GetProperty("sold").GetInt32() + counts.GetProperty("blocked").GetInt32())
            .ShouldBe(counts.GetProperty("roomSeatCount").GetInt32());
    }

    [Fact]
    public async Task Availability_works_before_open_sale()
    {
        await using var scenario = await ShowtimeAsync(onSale: false);

        var counts = await ReadAsync(await SendAsync(scenario.Client, HttpMethod.Get, Url(scenario.Showtime), scenario.Manager.Token));

        counts.GetProperty("roomSeatCount").GetInt32().ShouldBe(6);
        counts.GetProperty("available").GetInt32().ShouldBe(6);
    }

    [Fact]
    public async Task Availability_of_other_owner_returns_404()
    {
        await using var scenario = await ShowtimeAsync();
        var stranger = NewManager(scenario.Api);

        var response = await SendAsync(scenario.Client, HttpMethod.Get, Url(scenario.Showtime), stranger.Token);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await CodeAsync(response)).ShouldBe("SHOWTIME_NOT_FOUND");
    }

    [Fact]
    public async Task Availability_unknown_showtime_returns_404()
    {
        await using var scenario = await ShowtimeAsync();

        var response = await SendAsync(scenario.Client, HttpMethod.Get, Url(Guid.NewGuid()), scenario.Manager.Token);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Availability_is_visible_to_administrator()
    {
        await using var scenario = await ShowtimeAsync();
        var admin = scenario.Api.Tokens.For(Roles.Administrator);

        var response = await SendAsync(scenario.Client, HttpMethod.Get, Url(scenario.Showtime), admin);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadAsync(response)).GetProperty("roomSeatCount").GetInt32().ShouldBe(6);
    }

    [Fact]
    public async Task Availability_requires_a_manager_or_administrator()
    {
        await using var scenario = await ShowtimeAsync();
        var customer = scenario.Api.Tokens.For(Roles.Customer);

        (await SendAsync(scenario.Client, HttpMethod.Get, Url(scenario.Showtime), token: null))
            .StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await SendAsync(scenario.Client, HttpMethod.Get, Url(scenario.Showtime), customer))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }
}
