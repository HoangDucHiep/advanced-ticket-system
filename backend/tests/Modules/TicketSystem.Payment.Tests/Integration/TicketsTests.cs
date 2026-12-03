using System.Net;

using TicketSystem.Testing;

namespace TicketSystem.Payment.Tests.Integration;

/// <summary><c>GET /api/bookings/{id}/tickets</c> (FR-17): the owner sees one ticket per seat, nobody else sees anything.</summary>
public sealed class TicketsTests(ContainersFixture containers) : PaymentTestBase(containers)
{
    [Fact]
    public async Task Tickets_of_other_customer_returns_404()
    {
        await using var scenario = await PayableShowtimeAsync();
        var (held, payment) = await HeldAndIntentAsync(scenario);
        (await PostSucceededAsync(scenario.Client, payment.GetProperty("intentId").GetGuid(), held.Total)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await TicketCountAsync(held.BookingId)).ShouldBe(2);
        var stranger = NewCustomer(scenario.Api);

        var foreign = await SendAsync(scenario.Client, HttpMethod.Get, $"/api/bookings/{held.BookingId}/tickets", stranger.Token);

        foreign.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await CodeAsync(foreign)).ShouldBe("BOOKING_NOT_FOUND");
    }

    [Fact]
    public async Task Tickets_of_owner_returns_one_ticket_per_seat_ordered_by_label()
    {
        await using var scenario = await PayableShowtimeAsync();
        var (held, payment) = await HeldAndIntentAsync(scenario, "C1", "A2", "B1");
        (await PostSucceededAsync(scenario.Client, payment.GetProperty("intentId").GetGuid(), held.Total)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var response = await SendAsync(scenario.Client, HttpMethod.Get, $"/api/bookings/{held.BookingId}/tickets", held.Customer.Token);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var items = (await ReadAsync(response)).GetProperty("items").EnumerateArray().ToArray();
        items.Select(item => item.GetProperty("seatLabel").GetString()).ShouldBe(["A2", "B1", "C1"]);
        items.Select(item => item.GetProperty("bookingId").GetGuid()).ShouldAllBe(id => id == held.BookingId);
        items.Select(item => item.GetProperty("showtimeId").GetGuid()).ShouldAllBe(id => id == scenario.Showtime);
        items.Select(item => item.GetProperty("showtimeSeatId").GetGuid()).Order().ShouldBe(held.Seats.Order());
        items.Select(item => item.GetProperty("ticketId").GetGuid()).Distinct().Count().ShouldBe(3);
        items.Any(item => item.TryGetProperty("qr", out var qr) && qr.ValueKind != System.Text.Json.JsonValueKind.Null).ShouldBeFalse();
        foreach (var item in items)
        {
            (await ScalarAsync<string>("SELECT seat_label FROM ticketing.tickets WHERE id = @id", ("id", item.GetProperty("ticketId").GetGuid())))
                .ShouldBe(item.GetProperty("seatLabel").GetString());
        }
    }

    [Fact]
    public async Task Tickets_of_unpaid_booking_returns_404()
    {
        await using var scenario = await PayableShowtimeAsync();
        var held = await HoldAsync(scenario, NewCustomer(scenario.Api), "A1");

        var response = await SendAsync(scenario.Client, HttpMethod.Get, $"/api/bookings/{held.BookingId}/tickets", held.Customer.Token);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await CodeAsync(response)).ShouldBe("BOOKING_NOT_FOUND");
    }

    [Fact]
    public async Task Tickets_without_token_returns_401()
    {
        await using var scenario = await PayableShowtimeAsync();

        var response = await SendAsync(scenario.Client, HttpMethod.Get, $"/api/bookings/{Guid.NewGuid()}/tickets", null);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
