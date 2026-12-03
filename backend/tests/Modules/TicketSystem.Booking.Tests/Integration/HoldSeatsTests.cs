using System.Net;
using System.Net.Http.Json;

using TicketSystem.Testing;

namespace TicketSystem.Booking.Tests.Integration;

/// <summary>Holding n seats: the rules of the use case, the state it leaves in the database, the errors (M1-04).</summary>
public sealed class HoldSeatsTests(ContainersFixture containers) : BookingTestBase(containers)
{
    [Fact]
    public async Task HoldSeats_succeeds_and_writes_booking_lines_history_and_seats()
    {
        await using var scenario = await ShowtimeAsync();
        var (api, client, _, _, _, showtime) = scenario;
        var customer = NewCustomer(api);
        var seats = await SeatsAsync(showtime, "A1", "A2");

        var response = await HoldSeatsAsync(client, customer, showtime, seats);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var body = await ReadAsync(response);
        var bookingId = body.GetProperty("bookingId").GetGuid();
        response.Headers.Location!.ToString().ShouldEndWith($"/api/bookings/{bookingId}");
        body.GetProperty("status").GetString().ShouldBe("AwaitingPayment");
        body.GetProperty("totalAmount").GetInt64().ShouldBe(180_000);

        // State: read the database, not the response.
        (await ScalarAsync<string>("SELECT status FROM booking.bookings WHERE id = @id", ("id", bookingId))).ShouldBe("AwaitingPayment");
        (await ScalarAsync<Guid>("SELECT customer_id FROM booking.bookings WHERE id = @id", ("id", bookingId))).ShouldBe(customer.Id);
        (await ScalarAsync<Guid>("SELECT showtime_id FROM booking.bookings WHERE id = @id", ("id", bookingId))).ShouldBe(showtime);
        (await ScalarAsync<long>("SELECT total_amount FROM booking.bookings WHERE id = @id", ("id", bookingId))).ShouldBe(180_000);
        (await ScalarAsync<long>("SELECT count(*) FROM booking.booking_lines WHERE booking_id = @id", ("id", bookingId))).ShouldBe(2);
        (await ScalarAsync<long>(
            "SELECT count(*) FROM booking.booking_history WHERE booking_id = @id AND from_status IS NULL AND to_status = 'AwaitingPayment'",
            ("id", bookingId))).ShouldBe(1);

        foreach (var seat in seats)
        {
            (await StatusAsync(seat)).ShouldBe("Held");
            (await HoldIdAsync(seat)).ShouldBe(bookingId);
            (await ScalarAsync<long>("SELECT version FROM inventory.showtime_seats WHERE id = @id", ("id", seat))).ShouldBe(1);
            // expires_at is computed once from the database clock and written to both tables (identical values).
            (await ScalarAsync<bool>(
                "SELECT s.held_until = b.expires_at FROM inventory.showtime_seats s, booking.bookings b WHERE s.id = @seat AND b.id = @id",
                ("seat", seat), ("id", bookingId))).ShouldBeTrue();
        }

        var minutesLeft = await ScalarAsync<double>(
            "SELECT (extract(epoch FROM (expires_at - now())) / 60)::float8 FROM booking.bookings WHERE id = @id", ("id", bookingId));
        minutesLeft.ShouldBeInRange(14.0, 15.0);
    }

    [Fact]
    public async Task HoldSeats_missing_idempotency_key_returns_400()
    {
        await using var scenario = await ShowtimeAsync();
        var (api, client, _, _, _, showtime) = scenario;
        var seat = await SeatAsync(showtime, "A1");

        var response = await HoldSeatsAsync(client, NewCustomer(api), showtime, [seat], key: null);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await CodeAsync(response)).ShouldBe("IDEMPOTENCY_KEY_REQUIRED");
        (await StatusAsync(seat)).ShouldBe("Available");
    }

    [Theory]
    [InlineData("has space")]
    [InlineData("bad/char")]
    [InlineData("")]
    public async Task HoldSeats_malformed_idempotency_key_returns_400(string key)
    {
        await using var scenario = await ShowtimeAsync();
        var (api, client, _, _, _, showtime) = scenario;
        var seat = await SeatAsync(showtime, "A1");

        var response = await HoldSeatsAsync(client, NewCustomer(api), showtime, [seat], key);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await CodeAsync(response)).ShouldBe("IDEMPOTENCY_KEY_REQUIRED");
    }

    [Fact]
    public async Task HoldSeats_idempotency_key_of_65_characters_returns_400_and_64_is_accepted()
    {
        await using var scenario = await ShowtimeAsync();
        var (api, client, _, _, _, showtime) = scenario;
        var seats = await SeatsAsync(showtime, "A1", "A2");
        var customer = NewCustomer(api);

        var tooLong = await HoldSeatsAsync(client, customer, showtime, [seats[0]], new string('k', 65));
        var longest = await HoldSeatsAsync(client, customer, showtime, [seats[1]], new string('k', 64));

        tooLong.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await CodeAsync(tooLong)).ShouldBe("IDEMPOTENCY_KEY_REQUIRED");
        longest.StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task HoldSeats_without_token_returns_401_and_organizer_role_returns_403()
    {
        await using var scenario = await ShowtimeAsync();
        var (_, client, manager, _, _, showtime) = scenario;
        var seat = await SeatAsync(showtime, "A1");

        using var anonymous = new HttpRequestMessage(HttpMethod.Post, HoldUrl(showtime));
        anonymous.Headers.Add("Idempotency-Key", "k1");
        anonymous.Content = JsonContent.Create(new { seatIds = new[] { seat } });
        (await client.SendAsync(anonymous)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        using var asManager = new HttpRequestMessage(HttpMethod.Post, HoldUrl(showtime));
        asManager.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", manager);
        asManager.Headers.Add("Idempotency-Key", "k2");
        asManager.Content = JsonContent.Create(new { seatIds = new[] { seat } });
        (await client.SendAsync(asManager)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        (await StatusAsync(seat)).ShouldBe("Available");
    }

    [Fact]
    public async Task HoldSeats_empty_or_duplicate_seat_list_returns_400_and_changes_nothing()
    {
        await using var scenario = await ShowtimeAsync();
        var (api, client, _, _, _, showtime) = scenario;
        var customer = NewCustomer(api);
        var seat = await SeatAsync(showtime, "A1");

        var empty = await HoldSeatsAsync(client, customer, showtime, []);
        var duplicate = await HoldSeatsAsync(client, customer, showtime, [seat, seat]);

        empty.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        duplicate.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await StatusAsync(seat)).ShouldBe("Available");
        (await BookingCountAsync(customer.Id)).ShouldBe(0);
    }

    [Fact]
    public async Task HoldSeats_over_six_weight_returns_422()
    {
        await using var scenario = await ShowtimeAsync();
        var (api, client, _, _, _, showtime) = scenario;
        var customer = NewCustomer(api);

        // 7 single seats: A1..A6 and B1.
        var seven = await SeatsAsync(showtime, "A1", "A2", "A3", "A4", "A5", "A6", "B1");
        var sevenResponse = await HoldSeatsAsync(client, customer, showtime, seven);
        sevenResponse.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await CodeAsync(sevenResponse)).ShouldBe("BOOKING_TOO_LARGE");
        var sevenBody = await ReadAsync(sevenResponse);
        sevenBody.GetProperty("maxSeats").GetInt32().ShouldBe(6);
        sevenBody.GetProperty("requestedWeight").GetInt32().ShouldBe(7);

        // 4 couple seats count 2 each: 4 seats, weight 8.
        var couples = await SeatsAsync(showtime, "C1", "C2", "C3", "C4");
        var coupleResponse = await HoldSeatsAsync(client, customer, showtime, couples);
        coupleResponse.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await CodeAsync(coupleResponse)).ShouldBe("BOOKING_TOO_LARGE");
        var coupleBody = await ReadAsync(coupleResponse);
        coupleBody.GetProperty("maxSeats").GetInt32().ShouldBe(6);
        coupleBody.GetProperty("requestedWeight").GetInt32().ShouldBe(8);

        // 2 couple + 3 standard: 5 seats but weight 7 (a count of seats would let it through).
        var mixed = await SeatsAsync(showtime, "C1", "C2", "A1", "A2", "A3");
        var mixedResponse = await HoldSeatsAsync(client, customer, showtime, mixed);
        mixedResponse.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await ReadAsync(mixedResponse)).GetProperty("requestedWeight").GetInt32().ShouldBe(7);

        (await SeatsNotAvailableAsync(showtime)).ShouldBe(0);
        (await BookingCountAsync(customer.Id)).ShouldBe(0);
    }

    [Fact]
    public async Task HoldSeats_exactly_six_weight_is_accepted()
    {
        await using var scenario = await ShowtimeAsync();
        var (api, client, _, _, _, showtime) = scenario;
        var customer = NewCustomer(api);

        var threeCouples = await HoldSeatsAsync(client, customer, showtime, await SeatsAsync(showtime, "C1", "C2", "C3"));
        var sixSingles = await HoldSeatsAsync(client, customer, showtime, await SeatsAsync(showtime, "A1", "A2", "A3", "A4", "A5", "A6"));

        threeCouples.StatusCode.ShouldBe(HttpStatusCode.Created);
        sixSingles.StatusCode.ShouldBe(HttpStatusCode.Created);
        (await ScalarAsync<long>("SELECT sum(seat_weight)::bigint FROM booking.booking_lines")).ShouldBe(12);
    }

    [Fact]
    public async Task HoldSeats_seat_of_other_showtime_returns_422()
    {
        await using var scenario = await ShowtimeAsync();
        var (api, client, _, _, _, showtime) = scenario;
        var other = await AddShowtimeAsync(scenario, 3);
        var own = await SeatAsync(showtime, "A1");
        var foreign = await SeatAsync(other, "A2");
        var customer = NewCustomer(api);

        var response = await HoldSeatsAsync(client, customer, showtime, [own, foreign]);

        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await CodeAsync(response)).ShouldBe("INVALID_SEATS");
        (await ReadAsync(response)).GetProperty("seatIds").EnumerateArray().Select(id => id.GetGuid()).ShouldBe([foreign]);
        (await StatusAsync(own)).ShouldBe("Available");
        (await StatusAsync(foreign)).ShouldBe("Available");
        (await BookingCountAsync(customer.Id)).ShouldBe(0);
    }

    [Fact]
    public async Task HoldSeats_unknown_seat_id_returns_422()
    {
        await using var scenario = await ShowtimeAsync();
        var (api, client, _, _, _, showtime) = scenario;

        var response = await HoldSeatsAsync(client, NewCustomer(api), showtime, [Guid.NewGuid()]);

        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await CodeAsync(response)).ShouldBe("INVALID_SEATS");
    }

    [Fact]
    public async Task HoldSeats_not_on_sale_or_started_returns_404_or_409()
    {
        await using var notOnSale = await ShowtimeAsync(onSale: false);
        var seat = await SeatAsync(notOnSale.Showtime, "A1");
        var unknown = await HoldSeatsAsync(notOnSale.Client, NewCustomer(notOnSale.Api), notOnSale.Showtime, [seat]);
        unknown.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await CodeAsync(unknown)).ShouldBe("SHOWTIME_NOT_FOUND");
        (await StatusAsync(seat)).ShouldBe("Available");

        var missing = await HoldSeatsAsync(notOnSale.Client, NewCustomer(notOnSale.Api), Guid.NewGuid(), [seat]);
        missing.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await CodeAsync(missing)).ShouldBe("SHOWTIME_NOT_FOUND");

        await using var started = await ShowtimeAsync();
        var startedSeat = await SeatAsync(started.Showtime, "A1");
        // The host's clock is fake but the rule uses the database clock: move the start into the past by SQL.
        await ExecuteAsync(
            "UPDATE scheduling.showtimes SET starts_at = now() - interval '3 hours', ends_at = now() - interval '1 hour' WHERE id = @id",
            ("id", started.Showtime));
        var late = await HoldSeatsAsync(started.Client, NewCustomer(started.Api), started.Showtime, [startedSeat]);
        late.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await CodeAsync(late)).ShouldBe("SHOWTIME_STARTED");
        (await StatusAsync(startedSeat)).ShouldBe("Available");
    }

    [Fact]
    public async Task HoldSeats_blocked_sold_and_live_held_seats_are_unavailable_but_expired_hold_is_taken_over()
    {
        await using var scenario = await ShowtimeAsync();
        var (api, client, _, _, _, showtime) = scenario;
        var seats = await SeatsAsync(showtime, "A1", "A2", "A3", "A4");
        await ExecuteAsync("UPDATE inventory.showtime_seats SET status = 'Blocked' WHERE id = @id", ("id", seats[0]));
        await ExecuteAsync("UPDATE inventory.showtime_seats SET status = 'Sold' WHERE id = @id", ("id", seats[1]));
        await ExecuteAsync(
            "UPDATE inventory.showtime_seats SET status = 'Held', hold_id = gen_random_uuid(), held_until = now() + interval '5 minutes' WHERE id = @id",
            ("id", seats[2]));
        await ExecuteAsync(
            "UPDATE inventory.showtime_seats SET status = 'Held', hold_id = gen_random_uuid(), held_until = now() - interval '1 minute' WHERE id = @id",
            ("id", seats[3]));
        var customer = NewCustomer(api);

        var refused = await HoldSeatsAsync(client, customer, showtime, seats);
        refused.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await CodeAsync(refused)).ShouldBe("SEATS_UNAVAILABLE");
        (await ReadAsync(refused)).GetProperty("unavailableSeatIds").EnumerateArray().Select(id => id.GetGuid())
            .ShouldBe(seats[..3].Order().ToArray());

        var takenOver = await HoldSeatsAsync(client, customer, showtime, [seats[3]]);
        takenOver.StatusCode.ShouldBe(HttpStatusCode.Created);
        (await HoldIdAsync(seats[3])).ShouldBe((await ReadAsync(takenOver)).GetProperty("bookingId").GetGuid());
    }

    [Fact]
    public async Task HoldSeats_OneSeatAlreadyTaken_NoSeatIsHeld()
    {
        await using var scenario = await ShowtimeAsync();

        var (response, seats, y) = await TakenSeatScenarioAsync(scenario);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await CodeAsync(response)).ShouldBe("SEATS_UNAVAILABLE");
        (await ReadAsync(response)).GetProperty("unavailableSeatIds").EnumerateArray().Select(id => id.GetGuid()).ShouldBe([seats[2]]);

        // Read the database: A, B and D are untouched, Y has no booking.
        foreach (var free in new[] { seats[0], seats[1], seats[3] })
        {
            (await StatusAsync(free)).ShouldBe("Available");
            (await HoldIdAsync(free)).ShouldBeNull();
        }

        (await StatusAsync(seats[2])).ShouldBe("Held");
        (await BookingCountAsync(y)).ShouldBe(0);
    }
}
