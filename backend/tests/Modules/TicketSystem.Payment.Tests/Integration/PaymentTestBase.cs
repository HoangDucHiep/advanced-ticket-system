using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using TicketSystem.Payment.Application.Abstractions;
using TicketSystem.Testing;
using TicketSystem.Testing.Scenarios;
using TicketSystem.Testing.Stripe;

namespace TicketSystem.Payment.Tests.Integration;

/// <summary>
/// Base of the integration tests of M1-05. The host runs the real webhook verifier (signed with the test secret), the
/// real handlers and the real database; only the call to Stripe is replaced by <see cref="Gateway"/>. A webhook is built
/// as JSON and signed by <see cref="StripeTestSigner"/>, so the tests do not need the network. Every state assertion
/// reads the database with SQL.
/// </summary>
public abstract class PaymentTestBase(ContainersFixture containers) : ScenarioTestBase(containers)
{
    /// <summary>The fake of the payment provider, shared by the host of this test. Counts calls.</summary>
    private protected FakePaymentGateway Gateway { get; } = new();

    /// <summary>A held booking: who holds it, which seats, and what it costs.</summary>
    protected sealed record Held(Customer Customer, Guid BookingId, Guid[] Seats, long Total);

    /// <summary>The showtime scenario with the fake gateway in place of Stripe; <paramref name="configure"/> adds more replacements.</summary>
    protected Task<Scenario> PayableShowtimeAsync(Action<IServiceCollection>? configure = null) =>
        ShowtimeAsync(configure: services =>
        {
            services.RemoveAll<IPaymentGateway>();
            services.AddSingleton<IPaymentGateway>(Gateway);
            configure?.Invoke(services);
        });

    /// <summary>A showtime that talks to the real Stripe test mode (no fake). Needs <c>Stripe__SecretKey</c> in <c>.env</c>.</summary>
    protected Task<Scenario> StripeShowtimeAsync() => ShowtimeAsync();

    /// <summary>The customer holds the seats named by <paramref name="labels"/> through the API; returns the booking.</summary>
    protected async Task<Held> HoldAsync(Scenario scenario, Customer customer, params string[] labels)
    {
        var seats = await SeatsAsync(scenario.Showtime, labels);
        var response = await HoldSeatsAsync(scenario.Client, customer, scenario.Showtime, seats);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var body = await ReadAsync(response);
        return new Held(customer, body.GetProperty("bookingId").GetGuid(), seats, body.GetProperty("totalAmount").GetInt64());
    }

    /// <summary>The customer holds <paramref name="labels"/> (default <c>A1</c>, <c>B1</c>: 240 000) and asks to pay.</summary>
    protected async Task<(Held Booking, JsonElement Payment)> HeldAndIntentAsync(Scenario scenario, params string[] labels)
    {
        var held = await HoldAsync(scenario, NewCustomer(scenario.Api), labels.Length == 0 ? ["A1", "B1"] : labels);
        var response = await PostPaymentAsync(scenario.Client, held.Customer.Token, held.BookingId);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (held, await ReadAsync(response));
    }

    protected static Task<HttpResponseMessage> PostPaymentAsync(HttpClient client, string? token, Guid bookingId) =>
        SendAsync(client, HttpMethod.Post, $"/api/bookings/{bookingId}/payment", token);

    /// <summary>Builds the JSON of a Stripe event the way Stripe sends it; <paramref name="intentId"/> <c>null</c> sends no metadata.</summary>
    protected static string EventJson(
        string eventId, Guid? intentId, long amount, string type = "payment_intent.succeeded", string providerIntent = "pi_fake_1") =>
        JsonSerializer.Serialize(new
        {
            id = eventId,
            @object = "event",
            api_version = "2020-08-27",
            created = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            livemode = false,
            pending_webhooks = 1,
            type,
            data = new
            {
                @object = new
                {
                    id = providerIntent,
                    @object = "payment_intent",
                    amount,
                    currency = "vnd",
                    status = type == "payment_intent.succeeded" ? "succeeded" : "requires_payment_method",
                    metadata = intentId is null ? new Dictionary<string, string>() : new() { ["intent_id"] = intentId.Value.ToString() },
                },
            },
        });

    protected static string NewEventId() => $"evt_test_{Guid.NewGuid():N}";

    /// <summary>POSTs <paramref name="body"/> to the webhook; signed with the test secret unless <paramref name="signature"/> is given (<c>""</c> sends no header).</summary>
    protected static async Task<HttpResponseMessage> PostWebhookAsync(HttpClient client, string body, string? signature = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/webhooks/stripe")
        {
            Content = new StringContent(body, Encoding.UTF8, new MediaTypeHeaderValue("application/json")),
        };
        var header = signature ?? StripeTestSigner.Sign(body);
        if (header.Length > 0)
        {
            request.Headers.Add("Stripe-Signature", header);
        }

        return await client.SendAsync(request);
    }

    /// <summary>The webhook of a successful payment of <paramref name="intentId"/>.</summary>
    protected static Task<HttpResponseMessage> PostSucceededAsync(HttpClient client, Guid intentId, long amount, string? eventId = null) =>
        PostWebhookAsync(client, EventJson(eventId ?? NewEventId(), intentId, amount));

    protected Task<string?> BookingStatusAsync(Guid booking) =>
        ScalarAsync<string>("SELECT status FROM booking.bookings WHERE id = @id", ("id", booking));

    protected Task<string?> IntentStatusAsync(Guid booking) =>
        ScalarAsync<string>("SELECT status FROM payment.payment_intents WHERE booking_id = @id", ("id", booking));

    protected Task<long> IntentCountAsync(Guid booking) =>
        ScalarAsync<long>("SELECT count(*) FROM payment.payment_intents WHERE booking_id = @id", ("id", booking));

    protected Task<long> EventCountAsync() => ScalarAsync<long>("SELECT count(*) FROM payment.payment_events");

    protected Task<long> TicketCountAsync() => ScalarAsync<long>("SELECT count(*) FROM ticketing.tickets");

    protected Task<long> TicketCountAsync(Guid booking) =>
        ScalarAsync<long>("SELECT count(*) FROM ticketing.tickets WHERE booking_id = @id", ("id", booking));

    protected Task<long> PaidHistoryCountAsync(Guid booking) =>
        ScalarAsync<long>(
            "SELECT count(*) FROM booking.booking_history WHERE booking_id = @id AND from_status = 'AwaitingPayment' AND to_status = 'Paid'",
            ("id", booking));

    /// <summary>Asserts the booking and its seats are exactly as after the hold: nothing of the webhook is visible.</summary>
    protected async Task AssertStillAwaitingPaymentAsync(Held held)
    {
        (await BookingStatusAsync(held.BookingId)).ShouldBe("AwaitingPayment");
        (await ScalarAsync<bool>("SELECT closed_at IS NULL FROM booking.bookings WHERE id = @id", ("id", held.BookingId))).ShouldBeTrue();
        foreach (var seat in held.Seats)
        {
            (await StatusAsync(seat)).ShouldBe("Held");
            (await HoldIdAsync(seat)).ShouldBe(held.BookingId);
        }

        (await TicketCountAsync(held.BookingId)).ShouldBe(0);
        (await PaidHistoryCountAsync(held.BookingId)).ShouldBe(0);
    }

    /// <summary>Asserts the whole paid state: booking, seats, intent, history and one ticket per seat.</summary>
    protected async Task AssertPaidAsync(Held held)
    {
        (await BookingStatusAsync(held.BookingId)).ShouldBe("Paid");
        (await ScalarAsync<bool>("SELECT closed_at IS NOT NULL FROM booking.bookings WHERE id = @id", ("id", held.BookingId))).ShouldBeTrue();
        foreach (var seat in held.Seats)
        {
            (await StatusAsync(seat)).ShouldBe("Sold");
            (await HoldIdAsync(seat)).ShouldBeNull();
        }

        (await IntentStatusAsync(held.BookingId)).ShouldBe("Captured");
        (await ScalarAsync<bool>("SELECT captured_at IS NOT NULL FROM payment.payment_intents WHERE booking_id = @id", ("id", held.BookingId))).ShouldBeTrue();
        (await PaidHistoryCountAsync(held.BookingId)).ShouldBe(1);
        (await ScalarAsync<string>(
            "SELECT reason FROM booking.booking_history WHERE booking_id = @id AND to_status = 'Paid'", ("id", held.BookingId))).ShouldBe("PaymentSucceeded");
        (await TicketCountAsync(held.BookingId)).ShouldBe(held.Seats.Length);
        (await ScalarAsync<long>(
            "SELECT count(DISTINCT showtime_seat_id) FROM ticketing.tickets WHERE booking_id = @id AND showtime_seat_id = ANY(@seats) AND customer_id = @customer",
            ("id", held.BookingId), ("seats", held.Seats), ("customer", held.Customer.Id))).ShouldBe(held.Seats.Length);
    }
}
