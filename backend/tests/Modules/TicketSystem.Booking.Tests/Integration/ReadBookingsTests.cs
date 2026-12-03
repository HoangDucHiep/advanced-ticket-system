using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using TicketSystem.Testing;

namespace TicketSystem.Booking.Tests.Integration;

/// <summary>Prices come from the server; a booking is visible to its owner only (FR-10, FR-14).</summary>
public sealed class ReadBookingsTests(ContainersFixture containers) : BookingTestBase(containers)
{
    [Fact]
    public async Task Booking_price_comes_from_server()
    {
        await using var scenario = await ShowtimeAsync();
        var (api, client, _, _, _, showtime) = scenario;
        var customer = NewCustomer(api);
        var seats = await SeatsAsync(showtime, "C1", "A1", "B1"); // sent out of label order on purpose

        // A client that tries to name its own prices: the unknown fields must change nothing.
        using var request = new HttpRequestMessage(HttpMethod.Post, HoldUrl(showtime));
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", customer.Token);
        request.Headers.Add("Idempotency-Key", "price-test");
        request.Content = JsonContent.Create(new { seatIds = seats, price = 1, totalAmount = 1, prices = new List<int> { 1, 1, 1 } });
        var response = await client.SendAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var body = await ReadAsync(response);
        var lines = body.GetProperty("lines").EnumerateArray().ToArray();
        lines.Select(line => line.GetProperty("label").GetString()).ShouldBe(["A1", "B1", "C1"]);
        lines.Select(line => line.GetProperty("seatType").GetString()).ShouldBe([Standard, Vip, Couple]);
        lines.Select(line => line.GetProperty("price").GetInt64()).ShouldBe([90_000, 150_000, 200_000]);
        body.GetProperty("totalAmount").GetInt64().ShouldBe(440_000);

        var id = body.GetProperty("bookingId").GetGuid();
        (await ScalarAsync<long>("SELECT total_amount FROM booking.bookings WHERE id = @id", ("id", id))).ShouldBe(440_000);
        (await ScalarAsync<long>("SELECT sum(price)::bigint FROM booking.booking_lines WHERE booking_id = @id", ("id", id))).ShouldBe(440_000);
        (await ScalarAsync<long>("SELECT sum(seat_weight)::bigint FROM booking.booking_lines WHERE booking_id = @id", ("id", id))).ShouldBe(4);
    }

    [Fact]
    public async Task GetBooking_of_other_customer_returns_404()
    {
        await using var scenario = await ShowtimeAsync();
        var (api, client, _, _, _, showtime) = scenario;
        var owner = NewCustomer(api);
        var stranger = NewCustomer(api);
        var created = await HoldSeatsAsync(client, owner, showtime, await SeatsAsync(showtime, "A1"));
        var id = (await ReadAsync(created)).GetProperty("bookingId").GetGuid();

        var foreign = await SendAsync(client, HttpMethod.Get, $"/api/bookings/{id}", stranger.Token);
        var missing = await SendAsync(client, HttpMethod.Get, $"/api/bookings/{Guid.NewGuid()}", owner.Token);

        foreign.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await CodeAsync(foreign)).ShouldBe("BOOKING_NOT_FOUND");
        missing.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await CodeAsync(missing)).ShouldBe("BOOKING_NOT_FOUND");
    }

    [Fact]
    public async Task GetBooking_of_owner_returns_the_booking_with_showtime()
    {
        await using var scenario = await ShowtimeAsync();
        var (api, client, _, _, _, showtime) = scenario;
        var owner = NewCustomer(api);
        var created = await ReadAsync(await HoldSeatsAsync(client, owner, showtime, await SeatsAsync(showtime, "A1", "B1")));
        var id = created.GetProperty("bookingId").GetGuid();

        var response = await SendAsync(client, HttpMethod.Get, $"/api/bookings/{id}", owner.Token);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadAsync(response);
        body.GetProperty("bookingId").GetGuid().ShouldBe(id);
        body.GetProperty("status").GetString().ShouldBe("AwaitingPayment");
        body.GetProperty("totalAmount").GetInt64().ShouldBe(240_000);
        body.GetProperty("lines").GetArrayLength().ShouldBe(2);
        body.GetProperty("showtime").GetProperty("id").GetGuid().ShouldBe(showtime);
        body.GetProperty("showtime").GetProperty("movieTitle").GetString().ShouldBe("A movie");
        body.TryGetProperty("createdAt", out _).ShouldBeTrue();
        (body.TryGetProperty("payment", out var payment) && payment.ValueKind != JsonValueKind.Null).ShouldBeFalse();
    }

    [Fact]
    public async Task ListBookings_returns_only_own_bookings_newest_first()
    {
        await using var scenario = await ShowtimeAsync();
        var (api, client, _, _, _, showtime) = scenario;
        var mine = NewCustomer(api);
        var other = NewCustomer(api);
        var first = (await ReadAsync(await HoldSeatsAsync(client, mine, showtime, await SeatsAsync(showtime, "A1")))).GetProperty("bookingId").GetGuid();
        await Task.Delay(20);
        var second = (await ReadAsync(await HoldSeatsAsync(client, mine, showtime, await SeatsAsync(showtime, "A2", "A3")))).GetProperty("bookingId").GetGuid();
        await HoldSeatsAsync(client, other, showtime, await SeatsAsync(showtime, "A4"));

        var response = await SendAsync(client, HttpMethod.Get, "/api/bookings?page=1&pageSize=20", mine.Token);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadAsync(response);
        body.GetProperty("totalCount").GetInt32().ShouldBe(2);
        body.GetProperty("page").GetInt32().ShouldBe(1);
        body.GetProperty("pageSize").GetInt32().ShouldBe(20);
        var items = body.GetProperty("items").EnumerateArray().ToArray();
        items.Select(item => item.GetProperty("bookingId").GetGuid()).ShouldBe([second, first]);
        items[0].GetProperty("seatCount").GetInt32().ShouldBe(2);
        items[0].GetProperty("showtime").GetProperty("id").GetGuid().ShouldBe(showtime);
        items[0].GetProperty("showtime").GetProperty("movieTitle").GetString().ShouldBe("A movie");
        items[0].GetProperty("totalAmount").GetInt64().ShouldBe(180_000);
    }
}
