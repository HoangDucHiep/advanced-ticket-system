using TicketSystem.Shared.Abstractions.Domain;

namespace TicketSystem.Payment.Domain.Intents;

/// <summary>
/// Aggregate root: the payment of one booking (INV-05: one booking, one intent). Payment does not know what a
/// booking is; it only holds its id and the amount to collect.
/// Only its shape exists here. Every change is a conditional statement written by hand (the state is part of the
/// <c>WHERE</c>, concurrency.md #7): <c>INSERT ... ON CONFLICT (booking_id)</c> makes the intent,
/// <c>UPDATE ... WHERE status = 'Unpaid'</c> captures it. EF Core only maps the table, for the migration.
/// </summary>
internal sealed class PaymentIntent : AggregateRoot<PaymentIntentId>
{
    /// <summary>Gets the booking it pays for. No foreign key: another schema.</summary>
    public Guid BookingId { get; private set; }

    /// <summary>Gets the amount in dong (VND has no minor unit).</summary>
    public long Amount { get; private set; }

    /// <summary>Gets the currency; always <c>VND</c>.</summary>
    public string Currency { get; private set; } = null!;

    /// <summary>Gets the state.</summary>
    public PaymentIntentStatus Status { get; private set; }

    /// <summary>Gets the id at Stripe (<c>pi_...</c>); <c>null</c> until Stripe answered.</summary>
    public string? StripePaymentIntentId { get; private set; }

    /// <summary>Gets what the client gives Stripe.js to pay; <c>null</c> until Stripe answered.</summary>
    public string? StripeClientSecret { get; private set; }

    /// <summary>Gets when the intent was made.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gets when the money was collected.</summary>
    public DateTimeOffset? CapturedAt { get; private set; }

    /// <summary>For EF materialization only.</summary>
    private PaymentIntent()
    {
    }
}
