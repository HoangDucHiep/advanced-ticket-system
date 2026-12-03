namespace TicketSystem.Payment.Domain.Events;

/// <summary>
/// One notification received from the payment provider, kept verbatim (FR-31). Append-only (<c>REVOKE UPDATE, DELETE</c>)
/// and written only by hand-written SQL: <c>INSERT ... ON CONFLICT (stripe_event_id) DO NOTHING</c> is what makes a
/// notification run once (BR-17). EF Core only maps the table, for the migration.
/// </summary>
internal sealed class PaymentEvent
{
    /// <summary>Gets the insertion-ordered key.</summary>
    public long Id { get; private set; }

    /// <summary>Gets the id of the event at Stripe (<c>evt_...</c>, not a UUID).</summary>
    public string StripeEventId { get; private set; } = null!;

    /// <summary>Gets our intent, or <c>null</c> when the event matched none.</summary>
    public Guid? IntentId { get; private set; }

    /// <summary>Gets the type of the event, for example <c>payment_intent.succeeded</c>.</summary>
    public string Type { get; private set; } = null!;

    /// <summary>Gets the amount named by the event.</summary>
    public long? Amount { get; private set; }

    /// <summary>Gets the body of the notification as received.</summary>
    public string Payload { get; private set; } = null!;

    /// <summary>Gets when the notification arrived.</summary>
    public DateTimeOffset ReceivedAt { get; private set; }

    /// <summary>For EF materialization only.</summary>
    private PaymentEvent()
    {
    }
}
