using System.Text.Json;

using Microsoft.Extensions.Options;

using Stripe;

using TicketSystem.Payment.Application.Abstractions;
using TicketSystem.Payment.Domain.Intents;
using TicketSystem.Shared.Abstractions.Results;

using StripeCharge = global::Stripe.Charge;
using StripePaymentIntent = global::Stripe.PaymentIntent;

namespace TicketSystem.Payment.Infrastructure.Stripe;

/// <summary>
/// Checks the <c>Stripe-Signature</c> of a notification and flattens the event (concurrency.md #7, step 1). Only this
/// class turns a Stripe <see cref="Event"/> into our <see cref="WebhookEvent"/>.
/// </summary>
internal sealed class StripeWebhookReader(IOptions<StripeOptions> options) : IWebhookEventReader
{
    // Stripe's own default: a signed timestamp older than 5 minutes is refused, so a captured request cannot be replayed later.
    private const long ToleranceSeconds = 300;

    /// <inheritdoc />
    public Result<WebhookEvent> Read(string body, string? signatureHeader)
    {
        if (string.IsNullOrWhiteSpace(signatureHeader))
        {
            return PaymentErrors.InvalidWebhookSignature;
        }

        Event stripeEvent;
        try
        {
            // throwOnApiVersionMismatch is off: Stripe accounts move to newer API versions, and the fields read here are stable.
            stripeEvent = EventUtility.ConstructEvent(
                body, signatureHeader, options.Value.WebhookSecret, ToleranceSeconds, throwOnApiVersionMismatch: false);
        }
        catch (Exception exception) when (exception is StripeException or JsonException)
        {
            return PaymentErrors.InvalidWebhookSignature;
        }

        return new WebhookEvent(
            stripeEvent.Id,
            stripeEvent.Type,
            IntentIdOf(stripeEvent.Data?.Object),
            AmountOf(stripeEvent.Data?.Object),
            body);
    }

    private static Guid? IntentIdOf(IHasObject? data) =>
        data is IHasMetadata { Metadata: { } metadata }
        && metadata.TryGetValue(StripeFields.IntentIdMetadata, out var value)
        && Guid.TryParse(value, out var intentId)
            ? intentId
            : null;

    private static long? AmountOf(IHasObject? data) => data switch
    {
        StripePaymentIntent intent => intent.Amount,
        StripeCharge charge => charge.Amount,
        _ => null,
    };
}
