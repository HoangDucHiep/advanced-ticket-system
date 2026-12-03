using System.Net;

using TicketSystem.IdentityAccess.Contracts;
using TicketSystem.Testing;

namespace TicketSystem.Payment.Tests.Integration;

/// <summary><c>POST /api/bookings/{id}/payment</c>: one intent per booking, only for the owner, only while payable (FR-16).</summary>
public sealed class PaymentEndpointTests(ContainersFixture containers) : PaymentTestBase(containers)
{
    [Fact]
    public async Task Payment_returns_same_intent_on_second_call()
    {
        await using var scenario = await PayableShowtimeAsync();
        var held = await HoldAsync(scenario, NewCustomer(scenario.Api), "A1", "B1");

        var first = await PostPaymentAsync(scenario.Client, held.Customer.Token, held.BookingId);
        var second = await PostPaymentAsync(scenario.Client, held.Customer.Token, held.BookingId);

        first.StatusCode.ShouldBe(HttpStatusCode.OK);
        second.StatusCode.ShouldBe(HttpStatusCode.OK);
        var a = await ReadAsync(first);
        var b = await ReadAsync(second);
        b.GetProperty("intentId").GetGuid().ShouldBe(a.GetProperty("intentId").GetGuid());
        b.GetProperty("clientSecret").GetString().ShouldBe(a.GetProperty("clientSecret").GetString());
        a.GetProperty("clientSecret").GetString().ShouldNotBeNullOrEmpty();
        a.GetProperty("amount").GetInt64().ShouldBe(240_000);
        a.GetProperty("currency").GetString().ShouldBe("VND");
        a.GetProperty("status").GetString().ShouldBe("Unpaid");

        (await IntentCountAsync(held.BookingId)).ShouldBe(1);
        (await ScalarAsync<long>("SELECT count(*) FROM payment.payment_intents")).ShouldBe(1);
        (await ScalarAsync<Guid>("SELECT id FROM payment.payment_intents WHERE booking_id = @id", ("id", held.BookingId)))
            .ShouldBe(a.GetProperty("intentId").GetGuid());
        (await ScalarAsync<long>("SELECT amount FROM payment.payment_intents WHERE booking_id = @id", ("id", held.BookingId)))
            .ShouldBe(held.Total);
        (await ScalarAsync<string>("SELECT currency FROM payment.payment_intents WHERE booking_id = @id", ("id", held.BookingId)))
            .ShouldBe("VND");
        (await ScalarAsync<string>("SELECT stripe_client_secret FROM payment.payment_intents WHERE booking_id = @id", ("id", held.BookingId)))
            .ShouldBe(a.GetProperty("clientSecret").GetString());
        // The provider is called once: the second call finds the client secret already stored.
        Gateway.CreateCalls.ShouldBe(1);
    }

    [Fact]
    public async Task Payment_after_expires_at_returns_409_booking_expired()
    {
        await using var scenario = await PayableShowtimeAsync();
        var held = await HoldAsync(scenario, NewCustomer(scenario.Api), "A1", "B1");
        await ExecuteAsync(
            "UPDATE booking.bookings SET expires_at = now() - interval '1 minute' WHERE id = @id", ("id", held.BookingId));
        await ExecuteAsync(
            "UPDATE inventory.showtime_seats SET held_until = now() - interval '1 minute' WHERE hold_id = @id", ("id", held.BookingId));

        var response = await PostPaymentAsync(scenario.Client, held.Customer.Token, held.BookingId);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await CodeAsync(response)).ShouldBe("BOOKING_EXPIRED");
        (await IntentCountAsync(held.BookingId)).ShouldBe(0);
        Gateway.CreateCalls.ShouldBe(0);
    }

    [Fact]
    public async Task Payment_of_expired_status_booking_returns_409_booking_expired()
    {
        await using var scenario = await PayableShowtimeAsync();
        var held = await HoldAsync(scenario, NewCustomer(scenario.Api), "A1");
        await ExecuteAsync(
            "UPDATE booking.bookings SET status = 'Expired', closed_at = now() WHERE id = @id", ("id", held.BookingId));

        var response = await PostPaymentAsync(scenario.Client, held.Customer.Token, held.BookingId);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await CodeAsync(response)).ShouldBe("BOOKING_EXPIRED");
        (await IntentCountAsync(held.BookingId)).ShouldBe(0);
    }

    [Fact]
    public async Task Payment_of_cancelled_booking_returns_409_booking_not_payable()
    {
        await using var scenario = await PayableShowtimeAsync();
        var held = await HoldAsync(scenario, NewCustomer(scenario.Api), "A1");
        await ExecuteAsync(
            "UPDATE booking.bookings SET status = 'Cancelled', cancel_reason = 'Customer', closed_at = now() WHERE id = @id",
            ("id", held.BookingId));

        var response = await PostPaymentAsync(scenario.Client, held.Customer.Token, held.BookingId);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await CodeAsync(response)).ShouldBe("BOOKING_NOT_PAYABLE");
        (await IntentCountAsync(held.BookingId)).ShouldBe(0);
    }

    [Fact]
    public async Task Payment_of_paid_booking_returns_409_booking_already_paid()
    {
        await using var scenario = await PayableShowtimeAsync();
        var (held, payment) = await HeldAndIntentAsync(scenario);
        (await PostSucceededAsync(scenario.Client, payment.GetProperty("intentId").GetGuid(), held.Total)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await BookingStatusAsync(held.BookingId)).ShouldBe("Paid");

        var response = await PostPaymentAsync(scenario.Client, held.Customer.Token, held.BookingId);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await CodeAsync(response)).ShouldBe("BOOKING_ALREADY_PAID");
        (await IntentCountAsync(held.BookingId)).ShouldBe(1);
    }

    [Fact]
    public async Task Payment_of_other_customer_returns_404()
    {
        await using var scenario = await PayableShowtimeAsync();
        var held = await HoldAsync(scenario, NewCustomer(scenario.Api), "A1");
        var stranger = NewCustomer(scenario.Api);

        var foreign = await PostPaymentAsync(scenario.Client, stranger.Token, held.BookingId);
        var missing = await PostPaymentAsync(scenario.Client, stranger.Token, Guid.NewGuid());

        foreign.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await CodeAsync(foreign)).ShouldBe("BOOKING_NOT_FOUND");
        missing.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await CodeAsync(missing)).ShouldBe("BOOKING_NOT_FOUND");
        (await ScalarAsync<long>("SELECT count(*) FROM payment.payment_intents")).ShouldBe(0);
        Gateway.CreateCalls.ShouldBe(0);
    }

    [Fact]
    public async Task Payment_requires_a_customer()
    {
        await using var scenario = await PayableShowtimeAsync();
        var held = await HoldAsync(scenario, NewCustomer(scenario.Api), "A1");

        var anonymous = await PostPaymentAsync(scenario.Client, null, held.BookingId);
        var manager = await PostPaymentAsync(scenario.Client, scenario.Api.Tokens.For(Roles.TheaterManager), held.BookingId);

        anonymous.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        manager.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await IntentCountAsync(held.BookingId)).ShouldBe(0);
    }

    [Fact]
    public async Task Payment_when_provider_fails_returns_502_and_a_retry_reuses_the_intent()
    {
        await using var scenario = await PayableShowtimeAsync();
        var held = await HoldAsync(scenario, NewCustomer(scenario.Api), "A1");
        Gateway.Fail = true;

        var failed = await PostPaymentAsync(scenario.Client, held.Customer.Token, held.BookingId);

        failed.StatusCode.ShouldBe(HttpStatusCode.BadGateway);
        (await CodeAsync(failed)).ShouldBe("PAYMENT_PROVIDER_UNAVAILABLE");
        // The intent row was committed before the provider was called, and has no client secret yet.
        (await IntentCountAsync(held.BookingId)).ShouldBe(1);
        (await ScalarAsync<string>("SELECT stripe_client_secret FROM payment.payment_intents WHERE booking_id = @id", ("id", held.BookingId)))
            .ShouldBeNull();
        var intentId = await ScalarAsync<Guid>("SELECT id FROM payment.payment_intents WHERE booking_id = @id", ("id", held.BookingId));

        Gateway.Fail = false;
        var retry = await PostPaymentAsync(scenario.Client, held.Customer.Token, held.BookingId);

        retry.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadAsync(retry);
        body.GetProperty("intentId").GetGuid().ShouldBe(intentId);
        body.GetProperty("clientSecret").GetString().ShouldNotBeNullOrEmpty();
        (await IntentCountAsync(held.BookingId)).ShouldBe(1);
    }
}
