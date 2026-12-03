using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Payment.Application.Abstractions;

/// <summary>
/// Port that checks and reads a notification of the payment provider (concurrency.md #7, step 1). Implemented in
/// <c>Infrastructure/Stripe</c>; the handler only sees the flat <see cref="WebhookEvent"/>.
/// </summary>
internal interface IWebhookEventReader
{
    /// <summary>
    /// Verifies the signature of <paramref name="body"/> (the raw text, byte for byte as received) and reads it. Fails
    /// with <c>INVALID_WEBHOOK_SIGNATURE</c> when the signature is missing, wrong or too old, or when the body is not an event.
    /// </summary>
    Result<WebhookEvent> Read(string body, string? signatureHeader);
}

/// <summary>A verified notification, flat.</summary>
/// <param name="EventId">Id of the event at the provider (<c>evt_...</c>).</param>
/// <param name="Type">Type of the event, for example <c>payment_intent.succeeded</c>.</param>
/// <param name="IntentId">Our intent id from <c>metadata.intent_id</c>, or <c>null</c> when absent or not a UUID.</param>
/// <param name="Amount">Amount named by the event, or <c>null</c> when the event has none.</param>
/// <param name="Payload">The body as received.</param>
internal sealed record WebhookEvent(string EventId, string Type, Guid? IntentId, long? Amount, string Payload);
