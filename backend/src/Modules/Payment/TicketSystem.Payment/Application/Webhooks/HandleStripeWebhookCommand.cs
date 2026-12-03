using TicketSystem.Shared.Abstractions.Application;

namespace TicketSystem.Payment.Application.Webhooks;

/// <summary>
/// A notification from Stripe: the raw body, byte for byte, and the <c>Stripe-Signature</c> header. The signature covers
/// the raw text, so the body must not be parsed and written back before it is checked.
/// </summary>
public sealed record HandleStripeWebhookCommand(string Body, string? SignatureHeader)
    : ICommand<StripeWebhookResponse>;

/// <summary>What became of a notification that was accepted; Stripe only needs the 200, this is for logs and tests.</summary>
/// <param name="Outcome">One of the <see cref="WebhookOutcomes"/> values.</param>
public sealed record StripeWebhookResponse(string Outcome);

/// <summary>The outcomes of an accepted notification.</summary>
internal static class WebhookOutcomes
{
    /// <summary>The event id was recorded before: nothing was done again (BR-17).</summary>
    public const string Duplicate = "Duplicate";

    /// <summary>Recorded; its type needs no action in this milestone.</summary>
    public const string Recorded = "Recorded";

    /// <summary>Recorded; a payment succeeded for an intent that does not exist.</summary>
    public const string UnknownIntent = "UnknownIntent";

    /// <summary>Recorded; the amount paid is not the amount of the intent, so nothing was done.</summary>
    public const string AmountMismatch = "AmountMismatch";

    /// <summary>Recorded and the payment was announced to Booking.</summary>
    public const string Processed = "Processed";
}
