using TicketSystem.Shared.Abstractions.Events;

namespace TicketSystem.Payment.Contracts;

/// <summary>
/// The payment provider confirmed that an intent was paid, for the amount of the intent (R4). Delivered inside the
/// transaction of the webhook, so the booking, the seats and the tickets change with the payment event or not at all
/// (concurrency.md #7, ADR-0009).
/// </summary>
public sealed record PaymentSucceededIntegrationEvent(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid IntentId,
    Guid BookingId,
    long Amount) : IIntegrationEvent;
