using System.Net;

using Stripe;

using TicketSystem.IdentityAccess.Contracts;
using TicketSystem.Testing;
using TicketSystem.Testing.Stripe;

namespace TicketSystem.Payment.Tests.Integration;

/// <summary>
/// Tests against the real Stripe test mode (<c>Stripe__SecretKey</c> in <c>.env</c>, a <c>sk_test_...</c> key): they are skipped
/// when the key is missing. They prove what the fake gateway cannot: our request is accepted by Stripe for a VND amount,
/// and a REAL <c>payment_intent.succeeded</c> event is understood by our webhook (ADR-0010).
/// </summary>
public sealed class StripeIntegrationTests(ContainersFixture containers) : PaymentTestBase(containers)
{
    private const string Password = "J01-password-123";

    private static StripeClient NewStripeClient() => new(StripeFactAttribute.Key);

    [StripeFact]
    public async Task Stripe_contract_payment_returns_a_real_client_secret_for_a_vnd_amount()
    {
        await using var scenario = await StripeShowtimeAsync();
        var held = await HoldAsync(scenario, NewCustomer(scenario.Api), "A1", "B1");

        var response = await PostPaymentAsync(scenario.Client, held.Customer.Token, held.BookingId);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadAsync(response);
        var secret = body.GetProperty("clientSecret").GetString()!;
        secret.ShouldStartWith("pi_");
        secret.ShouldContain("_secret_");
        body.GetProperty("amount").GetInt64().ShouldBe(240_000);
        body.GetProperty("currency").GetString().ShouldBe("VND");

        var providerId = await ScalarAsync<string>(
            "SELECT stripe_payment_intent_id FROM payment.payment_intents WHERE booking_id = @id", ("id", held.BookingId));
        providerId.ShouldStartWith("pi_");
        secret.ShouldStartWith(providerId!);

        // What Stripe holds: VND is zero-decimal, so 240000 here means 240 000 dong, not 2 400.00 (no x100).
        var intent = await new PaymentIntentService(NewStripeClient()).GetAsync(providerId);
        intent.Amount.ShouldBe(240_000);
        intent.Currency.ShouldBe("vnd");
        intent.Metadata["intent_id"].ShouldBe(body.GetProperty("intentId").GetString());
    }

    [StripeFact]
    public async Task J01_happy_path()
    {
        // Admin -> manager: movie, room, showtime, open sale, through the HTTP API (the manager/admin tokens come from
        // the test token helper; the Identity role contract is the fake one, as in every other module test).
        await using var scenario = await StripeShowtimeAsync();
        var (api, client, _, _, _, showtime) = scenario;

        // Customer: real register + login endpoints.
        var email = $"j01-{Guid.NewGuid():N}@example.com";
        var registered = await SendAsync(client, HttpMethod.Post, "/api/auth/register", null, new { email, password = Password });
        registered.StatusCode.ShouldBe(HttpStatusCode.Created);
        var customerId = (await ReadAsync(registered)).GetProperty("id").GetGuid();
        var login = await SendAsync(client, HttpMethod.Post, "/api/auth/login", null, new { email, password = Password });
        login.StatusCode.ShouldBe(HttpStatusCode.OK);
        var token = (await ReadAsync(login)).GetProperty("accessToken").GetString()!;
        // The host uses the fake role contract: tell it what the real Identity module knows about this user.
        api.RoleProvider.SetRole(customerId, Roles.Customer);

        // Seat map -> hold two seats.
        var map = await ReadAsync(await SendAsync(client, HttpMethod.Get, $"/api/showtimes/{showtime}/seats", null));
        var seats = map.GetProperty("seats").EnumerateArray()
            .Where(seat => seat.GetProperty("status").GetString() == "Available")
            .OrderBy(seat => seat.GetProperty("label").GetString(), StringComparer.Ordinal)
            .Take(2).ToArray();
        seats.Length.ShouldBe(2);
        var seatIds = seats.Select(seat => seat.GetProperty("id").GetGuid()).ToArray();
        var expected = seats.Sum(seat => seat.GetProperty("price").GetInt64());
        var held = await HoldSeatsAsync(client, new Customer(customerId, token), showtime, seatIds);
        held.StatusCode.ShouldBe(HttpStatusCode.Created);
        var bookingId = (await ReadAsync(held)).GetProperty("bookingId").GetGuid();

        // Pay: our API creates the PaymentIntent at Stripe; the "client" confirms it with a test card.
        var payment = await ReadAsync(await PostPaymentAsync(client, token, bookingId));
        payment.GetProperty("amount").GetInt64().ShouldBe(expected);
        var intentId = payment.GetProperty("intentId").GetGuid();
        var providerId = (await ScalarAsync<string>(
            "SELECT stripe_payment_intent_id FROM payment.payment_intents WHERE id = @id", ("id", intentId)))!;

        var stripe = NewStripeClient();
        var confirmed = await new PaymentIntentService(stripe).ConfirmAsync(
            providerId, new PaymentIntentConfirmOptions { PaymentMethod = "pm_card_visa" });
        confirmed.Status.ShouldBe("succeeded");

        // The REAL event of that payment, as Stripe made it. Events appear a moment after the payment: poll.
        var json = await WaitForSucceededEventAsync(stripe, providerId);

        // Deliver it the way Stripe would, signed with our webhook secret.
        var webhook = await PostWebhookAsync(client, json);
        webhook.StatusCode.ShouldBe(HttpStatusCode.OK);

        var booking = await ReadAsync(await SendAsync(client, HttpMethod.Get, $"/api/bookings/{bookingId}", token));
        booking.GetProperty("status").GetString().ShouldBe("Paid");
        booking.GetProperty("payment").GetProperty("status").GetString().ShouldBe("Captured");
        await AssertPaidAsync(new Held(new Customer(customerId, token), bookingId, seatIds, expected));
        (await EventCountAsync()).ShouldBe(1);

        var tickets = await ReadAsync(await SendAsync(client, HttpMethod.Get, $"/api/bookings/{bookingId}/tickets", token));
        tickets.GetProperty("items").GetArrayLength().ShouldBe(2);
    }

    private static async Task<string> WaitForSucceededEventAsync(StripeClient stripe, string providerIntentId)
    {
        var events = new EventService(stripe);
        for (var attempt = 0; attempt < 15; attempt++)
        {
            var page = await events.ListAsync(new EventListOptions { Type = "payment_intent.succeeded", Limit = 50 });
            var match = page.Data.FirstOrDefault(e => e.Data.Object is PaymentIntent intent && intent.Id == providerIntentId);
            if (match is not null)
            {
                return match.ToJson();
            }

            await Task.Delay(TimeSpan.FromSeconds(1));
        }

        throw new TimeoutException($"Stripe did not list a payment_intent.succeeded event for {providerIntentId} within 15 seconds.");
    }
}
