using System.Net;

using TicketSystem.IdentityAccess.Contracts;
using TicketSystem.Testing;

namespace TicketSystem.Inventory.Tests.Integration;

/// <summary>Blocking and unblocking seats: all or nothing, only from the source state, version bumped (FR-20, BR-11, INV-05).</summary>
public sealed class BlockSeatsTests(ContainersFixture containers) : InventoryTestBase(containers)
{
    private static string Block(Guid showtime) => $"/api/manager/showtimes/{showtime}/seats/block";

    private static string Unblock(Guid showtime) => $"/api/manager/showtimes/{showtime}/seats/unblock";

    [Fact]
    public async Task Block_seats_marks_them_blocked_and_bumps_version()
    {
        await using var scenario = await ShowtimeAsync();
        var (_, client, manager, showtime) = scenario;
        var seats = await SeatsAsync(showtime, "A1", "B2");
        var untouched = await SeatAsync(showtime, "A2");

        var response = await SendAsync(client, HttpMethod.Post, Block(showtime), manager.Token, new { seatIds = seats });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadAsync(response)).GetProperty("blocked").EnumerateArray().Select(id => id.GetGuid()).ShouldBe(seats);
        foreach (var seat in seats)
        {
            (await StatusAsync(seat)).ShouldBe("Blocked");
            (await VersionAsync(seat)).ShouldBe(1);
        }

        (await StatusAsync(untouched)).ShouldBe("Available");
        (await VersionAsync(untouched)).ShouldBe(0);
    }

    [Fact]
    public async Task Block_seats_all_or_nothing()
    {
        await using var scenario = await ShowtimeAsync();
        var (api, client, manager, showtime) = scenario;
        var free = await SeatAsync(showtime, "A1");
        var held = await SeatAsync(showtime, "A2");
        await HoldAsync(held, api.Time.GetUtcNow().AddMinutes(10));

        var response = await SendAsync(client, HttpMethod.Post, Block(showtime), manager.Token, new { seatIds = new[] { free, held } });

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var problem = await ReadAsync(response);
        problem.GetProperty("code").GetString().ShouldBe("SEATS_NOT_BLOCKABLE");
        problem.GetProperty("seatIds").EnumerateArray().Select(id => id.GetGuid()).ShouldBe([held]);
        (await StatusAsync(free)).ShouldBe("Available"); // the free seat listed first was not blocked
        (await VersionAsync(free)).ShouldBe(0);
        (await StatusAsync(held)).ShouldBe("Held");
        (await VersionAsync(held)).ShouldBe(0);
    }

    [Fact]
    public async Task Block_sold_or_blocked_seat_returns_409()
    {
        await using var scenario = await ShowtimeAsync();
        var (_, client, manager, showtime) = scenario;
        var sold = await SeatAsync(showtime, "A1");
        var blocked = await SeatAsync(showtime, "A2");
        await SellAsync(sold);
        await SetStatusAsync(blocked, "Blocked");

        var response = await SendAsync(client, HttpMethod.Post, Block(showtime), manager.Token, new { seatIds = new[] { sold, blocked } });

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ReadAsync(response)).GetProperty("seatIds").EnumerateArray().Select(id => id.GetGuid())
            .ShouldBe([sold, blocked], ignoreOrder: true);
        (await StatusAsync(sold)).ShouldBe("Sold");
    }

    [Fact]
    public async Task Block_seat_with_expired_hold_succeeds_and_clears_the_hold()
    {
        await using var scenario = await ShowtimeAsync();
        var (api, client, manager, showtime) = scenario;
        var seat = await SeatAsync(showtime, "A1");
        await HoldAsync(seat, api.Time.GetUtcNow().AddMinutes(-1));

        var response = await SendAsync(client, HttpMethod.Post, Block(showtime), manager.Token, new { seatIds = new[] { seat } });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await StatusAsync(seat)).ShouldBe("Blocked");
        (await ScalarAsync<Guid?>("SELECT hold_id FROM inventory.showtime_seats WHERE id = @seat", ("seat", seat))).ShouldBeNull();
        (await ScalarAsync<DateTimeOffset?>("SELECT held_until FROM inventory.showtime_seats WHERE id = @seat", ("seat", seat))).ShouldBeNull();
    }

    [Fact]
    public async Task Block_seats_of_other_owner_returns_404_and_changes_nothing()
    {
        await using var scenario = await ShowtimeAsync();
        var (api, client, _, showtime) = scenario;
        var seat = await SeatAsync(showtime, "A1");
        var stranger = NewManager(api);

        var block = await SendAsync(client, HttpMethod.Post, Block(showtime), stranger.Token, new { seatIds = new[] { seat } });
        var unblock = await SendAsync(client, HttpMethod.Post, Unblock(showtime), stranger.Token, new { seatIds = new[] { seat } });

        foreach (var response in new[] { block, unblock })
        {
            response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            (await CodeAsync(response)).ShouldBe("SHOWTIME_NOT_FOUND");
        }

        (await StatusAsync(seat)).ShouldBe("Available");
        (await VersionAsync(seat)).ShouldBe(0);
    }

    [Fact]
    public async Task Block_seats_as_administrator_succeeds_on_any_showtime()
    {
        await using var scenario = await ShowtimeAsync();
        var (api, client, _, showtime) = scenario;
        var seat = await SeatAsync(showtime, "A1");

        var response = await SendAsync(
            client, HttpMethod.Post, Block(showtime), api.Tokens.For(Roles.Administrator), new { seatIds = new[] { seat } });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await StatusAsync(seat)).ShouldBe("Blocked");
    }

    [Fact]
    public async Task Block_seat_of_another_showtime_returns_422_and_changes_nothing()
    {
        await using var scenario = await ShowtimeAsync();
        var (_, client, manager, showtime) = scenario;
        var mine = await SeatAsync(showtime, "A1");
        var stranger = Guid.NewGuid();

        var response = await SendAsync(client, HttpMethod.Post, Block(showtime), manager.Token, new { seatIds = new[] { mine, stranger } });

        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var problem = await ReadAsync(response);
        problem.GetProperty("code").GetString().ShouldBe("INVALID_SEATS");
        problem.GetProperty("seatIds").EnumerateArray().Select(id => id.GetGuid()).ShouldBe([stranger]);
        (await StatusAsync(mine)).ShouldBe("Available");
    }

    [Fact]
    public async Task Block_duplicate_seat_ids_returns_422()
    {
        await using var scenario = await ShowtimeAsync();
        var (_, client, manager, showtime) = scenario;
        var seat = await SeatAsync(showtime, "A1");

        var response = await SendAsync(client, HttpMethod.Post, Block(showtime), manager.Token, new { seatIds = new[] { seat, seat } });

        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var problem = await ReadAsync(response);
        problem.GetProperty("code").GetString().ShouldBe("INVALID_SEATS");
        problem.GetProperty("seatIds").EnumerateArray().Select(id => id.GetGuid()).ShouldBe([seat]); // the id listed twice
        (await StatusAsync(seat)).ShouldBe("Available");
    }

    [Fact]
    public async Task Block_with_no_seats_or_no_body_returns_400()
    {
        await using var scenario = await ShowtimeAsync();
        var (_, client, manager, showtime) = scenario;

        var empty = await SendAsync(client, HttpMethod.Post, Block(showtime), manager.Token, new { seatIds = Array.Empty<Guid>() });
        var missing = await SendAsync(client, HttpMethod.Post, Block(showtime), manager.Token, new { });

        empty.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        missing.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Block_seats_of_cancelled_showtime_returns_409()
    {
        await using var scenario = await ShowtimeAsync();
        var (_, client, manager, showtime) = scenario;
        var seat = await SeatAsync(showtime, "A1");
        await TestSql.ExecuteAsync(
            Containers.PostgresConnectionString,
            "UPDATE scheduling.showtimes SET status = 'Cancelled', cancelled_at = now() WHERE id = @id",
            ("id", showtime));

        var block = await SendAsync(client, HttpMethod.Post, Block(showtime), manager.Token, new { seatIds = new[] { seat } });
        var unblock = await SendAsync(client, HttpMethod.Post, Unblock(showtime), manager.Token, new { seatIds = new[] { seat } });

        foreach (var response in new[] { block, unblock })
        {
            response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
            (await CodeAsync(response)).ShouldBe("SHOWTIME_CANCELLED");
        }

        (await StatusAsync(seat)).ShouldBe("Available");
    }

    [Fact]
    public async Task Block_and_unblock_require_a_manager_or_administrator()
    {
        await using var scenario = await ShowtimeAsync();
        var (api, client, _, showtime) = scenario;
        var body = new { seatIds = new[] { await SeatAsync(showtime, "A1") } };
        var customer = api.Tokens.For(Roles.Customer);

        foreach (var url in new[] { Block(showtime), Unblock(showtime) })
        {
            (await SendAsync(client, HttpMethod.Post, url, token: null, body)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            (await SendAsync(client, HttpMethod.Post, url, customer, body)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }
    }

    [Fact]
    public async Task Unblock_returns_seats_to_available_and_bumps_version()
    {
        await using var scenario = await ShowtimeAsync();
        var (_, client, manager, showtime) = scenario;
        var seats = await SeatsAsync(showtime, "A1", "A2");
        (await SendAsync(client, HttpMethod.Post, Block(showtime), manager.Token, new { seatIds = seats })).EnsureSuccessStatusCode();

        var response = await SendAsync(client, HttpMethod.Post, Unblock(showtime), manager.Token, new { seatIds = seats });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadAsync(response)).GetProperty("unblocked").EnumerateArray().Select(id => id.GetGuid()).ShouldBe(seats);
        foreach (var seat in seats)
        {
            (await StatusAsync(seat)).ShouldBe("Available");
            (await VersionAsync(seat)).ShouldBe(2); // one change to Blocked, one back
        }
    }

    [Fact]
    public async Task Unblock_all_or_nothing_when_a_seat_is_not_blocked()
    {
        await using var scenario = await ShowtimeAsync();
        var (_, client, manager, showtime) = scenario;
        var blocked = await SeatAsync(showtime, "A1");
        var available = await SeatAsync(showtime, "A2");
        await SetStatusAsync(blocked, "Blocked");

        var response = await SendAsync(client, HttpMethod.Post, Unblock(showtime), manager.Token, new { seatIds = new[] { blocked, available } });

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var problem = await ReadAsync(response);
        problem.GetProperty("code").GetString().ShouldBe("SEATS_NOT_UNBLOCKABLE");
        problem.GetProperty("seatIds").EnumerateArray().Select(id => id.GetGuid()).ShouldBe([available]);
        (await StatusAsync(blocked)).ShouldBe("Blocked"); // still blocked
        (await VersionAsync(blocked)).ShouldBe(0);
    }
}
