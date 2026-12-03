using System.Net;

using Microsoft.Extensions.DependencyInjection;

using TicketSystem.Booking.Contracts;
using TicketSystem.Shared.Abstractions.Events;
using TicketSystem.Testing;
using TicketSystem.Testing.Stripe;

namespace TicketSystem.Payment.Tests.Integration;

/// <summary>
/// <c>POST /api/webhooks/stripe</c> (FR-38, concurrency.md #7 "Nhận"): the signature is checked, a repeated event does
/// nothing, and a payment is all-or-nothing across Payment, Booking, Inventory and Ticketing (ADR-0009).
/// </summary>
public sealed class WebhookTests(ContainersFixture containers) : PaymentTestBase(containers)
{
    [Fact]
    public async Task Webhook_invalid_signature_returns_400()
    {
        await using var scenario = await PayableShowtimeAsync();
        var (held, payment) = await HeldAndIntentAsync(scenario);
        var intentId = payment.GetProperty("intentId").GetGuid();
        var body = EventJson(NewEventId(), intentId, held.Total);

        var wrongSecret = await PostWebhookAsync(scenario.Client, body, StripeTestSigner.Sign(body, secret: "whsec_other"));
        var tampered = await PostWebhookAsync(scenario.Client, body, StripeTestSigner.Sign(body.Replace("240000", "1", StringComparison.Ordinal)));
        var stale = await PostWebhookAsync(scenario.Client, body, StripeTestSigner.Sign(body, DateTimeOffset.UtcNow.AddHours(-1)));
        var missing = await PostWebhookAsync(scenario.Client, body, signature: "");
        var garbage = await PostWebhookAsync(scenario.Client, body, signature: "not-a-signature");

        foreach (var response in new[] { wrongSecret, tampered, stale, missing, garbage })
        {
            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
            (await CodeAsync(response)).ShouldBe("INVALID_WEBHOOK_SIGNATURE");
        }

        // Nothing changed, not even the event row.
        (await EventCountAsync()).ShouldBe(0);
        await AssertStillAwaitingPaymentAsync(held);
        (await IntentStatusAsync(held.BookingId)).ShouldBe("Unpaid");
    }

    [Fact]
    public async Task Webhook_unreadable_payload_returns_400()
    {
        await using var scenario = await PayableShowtimeAsync();

        var response = await PostWebhookAsync(scenario.Client, "this is not json");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await CodeAsync(response)).ShouldBe("INVALID_WEBHOOK_SIGNATURE");
        (await EventCountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Webhook_same_event_twice_issues_tickets_once()
    {
        await using var scenario = await PayableShowtimeAsync();
        var (held, payment) = await HeldAndIntentAsync(scenario);
        var intentId = payment.GetProperty("intentId").GetGuid();
        var body = EventJson(NewEventId(), intentId, held.Total);

        var first = await PostWebhookAsync(scenario.Client, body);
        var second = await PostWebhookAsync(scenario.Client, body);

        first.StatusCode.ShouldBe(HttpStatusCode.OK);
        second.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await EventCountAsync()).ShouldBe(1);
        (await TicketCountAsync()).ShouldBe(2);
        await AssertPaidAsync(held);
        var eventRow = await ScalarAsync<Guid>("SELECT intent_id FROM payment.payment_events");
        eventRow.ShouldBe(intentId);
        (await ScalarAsync<long>("SELECT amount FROM payment.payment_events")).ShouldBe(held.Total);
        (await ScalarAsync<string>("SELECT type FROM payment.payment_events")).ShouldBe("payment_intent.succeeded");
    }

    [Fact]
    public async Task Webhook_failure_inside_transaction_rolls_back_everything()
    {
        // A handler of BookingPaid that throws, registered after the real one: by then the event row, the booking, the
        // seats, the intent and the tickets are all written inside the transaction, and every one of them must vanish.
        await using var scenario = await PayableShowtimeAsync(
            services => services.AddScoped<IEventHandler<BookingPaidIntegrationEvent>, ThrowingBookingPaidHandler>());
        var (held, payment) = await HeldAndIntentAsync(scenario);

        var response = await PostSucceededAsync(scenario.Client, payment.GetProperty("intentId").GetGuid(), held.Total);

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        (await EventCountAsync()).ShouldBe(0);
        (await TicketCountAsync()).ShouldBe(0);
        await AssertStillAwaitingPaymentAsync(held);
        (await IntentStatusAsync(held.BookingId)).ShouldBe("Unpaid");
        (await ScalarAsync<bool>("SELECT captured_at IS NULL FROM payment.payment_intents WHERE booking_id = @id", ("id", held.BookingId))).ShouldBeTrue();
    }

    [Fact]
    public async Task Webhook_amount_mismatch_issues_no_tickets()
    {
        await using var scenario = await PayableShowtimeAsync();
        var (held, payment) = await HeldAndIntentAsync(scenario);
        var intentId = payment.GetProperty("intentId").GetGuid();

        var response = await PostSucceededAsync(scenario.Client, intentId, held.Total - 1);

        // Stripe is told "received" (retrying cannot fix a wrong amount) but nothing is granted; the event is kept for the trace.
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await EventCountAsync()).ShouldBe(1);
        (await ScalarAsync<long>("SELECT amount FROM payment.payment_events")).ShouldBe(held.Total - 1);
        (await TicketCountAsync()).ShouldBe(0);
        await AssertStillAwaitingPaymentAsync(held);
        (await IntentStatusAsync(held.BookingId)).ShouldBe("Unpaid");
    }

    [Fact]
    public async Task Webhook_of_other_event_type_is_recorded_and_ignored()
    {
        await using var scenario = await PayableShowtimeAsync();
        var (held, payment) = await HeldAndIntentAsync(scenario);
        var intentId = payment.GetProperty("intentId").GetGuid();

        var response = await PostWebhookAsync(
            scenario.Client, EventJson(NewEventId(), intentId, held.Total, type: "payment_intent.payment_failed"));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await EventCountAsync()).ShouldBe(1);
        (await ScalarAsync<string>("SELECT type FROM payment.payment_events")).ShouldBe("payment_intent.payment_failed");
        (await ScalarAsync<Guid>("SELECT intent_id FROM payment.payment_events")).ShouldBe(intentId);
        await AssertStillAwaitingPaymentAsync(held);
        (await IntentStatusAsync(held.BookingId)).ShouldBe("Unpaid");
    }

    [Fact]
    public async Task Webhook_of_unknown_intent_returns_200_and_records_the_event_without_intent()
    {
        await using var scenario = await PayableShowtimeAsync();
        var (held, _) = await HeldAndIntentAsync(scenario);

        var unknown = await PostSucceededAsync(scenario.Client, Guid.NewGuid(), held.Total);
        var noMetadata = await PostWebhookAsync(scenario.Client, EventJson(NewEventId(), null, held.Total));

        unknown.StatusCode.ShouldBe(HttpStatusCode.OK);
        noMetadata.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await EventCountAsync()).ShouldBe(2);
        (await ScalarAsync<long>("SELECT count(*) FROM payment.payment_events WHERE intent_id IS NULL")).ShouldBe(2);
        (await TicketCountAsync()).ShouldBe(0);
        await AssertStillAwaitingPaymentAsync(held);
    }

    [Fact]
    public async Task Webhook_after_the_booking_expired_issues_no_tickets()
    {
        // Late payment (R4): the money arrived after expires_at. Granting the seats could sell a seat twice, so the
        // booking stays as it is; the refund is M2-07.
        await using var scenario = await PayableShowtimeAsync();
        var (held, payment) = await HeldAndIntentAsync(scenario);
        await ExecuteAsync("UPDATE booking.bookings SET expires_at = now() - interval '1 minute' WHERE id = @id", ("id", held.BookingId));

        var response = await PostSucceededAsync(scenario.Client, payment.GetProperty("intentId").GetGuid(), held.Total);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await EventCountAsync()).ShouldBe(1);
        (await TicketCountAsync()).ShouldBe(0);
        await AssertStillAwaitingPaymentAsync(held);
        (await IntentStatusAsync(held.BookingId)).ShouldBe("Unpaid");
    }

    [Fact]
    public async Task Webhook_marks_booking_paid_and_booking_shows_payment_captured()
    {
        await using var scenario = await PayableShowtimeAsync();
        var (held, payment) = await HeldAndIntentAsync(scenario);
        var url = $"/api/bookings/{held.BookingId}";

        var before = await ReadAsync(await SendAsync(scenario.Client, HttpMethod.Get, url, held.Customer.Token));
        before.GetProperty("status").GetString().ShouldBe("AwaitingPayment");
        before.GetProperty("payment").GetProperty("status").GetString().ShouldBe("Unpaid");

        (await PostSucceededAsync(scenario.Client, payment.GetProperty("intentId").GetGuid(), held.Total)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var after = await ReadAsync(await SendAsync(scenario.Client, HttpMethod.Get, url, held.Customer.Token));
        after.GetProperty("status").GetString().ShouldBe("Paid");
        after.GetProperty("payment").GetProperty("status").GetString().ShouldBe("Captured");
        after.GetProperty("payment").GetProperty("refundStatus").ValueKind.ShouldBe(System.Text.Json.JsonValueKind.Null);
        await AssertPaidAsync(held);
    }

    private sealed class ThrowingBookingPaidHandler : IEventHandler<BookingPaidIntegrationEvent>
    {
        public Task HandleAsync(BookingPaidIntegrationEvent @event, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Forced failure after the tickets were written.");
    }
}
