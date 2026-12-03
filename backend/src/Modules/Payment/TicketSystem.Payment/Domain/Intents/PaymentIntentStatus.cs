namespace TicketSystem.Payment.Domain.Intents;

/// <summary>The states of a <see cref="PaymentIntent"/> (state-machines.md, ADR-0010); stored as text under these names.</summary>
internal enum PaymentIntentStatus
{
    Unpaid,
    Closed,
    Captured,
    RefundPending,
    Refunded,
}
