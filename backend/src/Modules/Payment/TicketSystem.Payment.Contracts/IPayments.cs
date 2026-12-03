using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Payment.Contracts;

/// <summary>
/// What Booking may ask of Payment (R4). Payment does not know what a booking is: it gets an id and an amount, and
/// reports the outcome of a payment with <see cref="PaymentSucceededIntegrationEvent"/>. Methods marked "in the
/// caller's unit of work" run on the connection and transaction of the request (ADR-0008).
/// </summary>
public interface IPayments
{
    /// <summary>
    /// In the caller's unit of work: returns the payment intent of the booking, creating it as <c>Unpaid</c> the first
    /// time (one booking, one intent: <c>UNIQUE (booking_id)</c>). Never calls the payment provider.
    /// </summary>
    Task<PaymentIntentDto> EnsureIntentAsync(Guid bookingId, long amount, CancellationToken ct);

    /// <summary>
    /// Outside any transaction of the caller: when the intent has no client secret yet, creates it at the payment
    /// provider (idempotency key = intent id) and saves the provider ids in a unit of work of its own. Fails with
    /// <c>PAYMENT_PROVIDER_UNAVAILABLE</c> when the provider fails; calling again is safe.
    /// </summary>
    Task<Result<PaymentIntentDto>> ConnectProviderAsync(Guid intentId, CancellationToken ct);

    /// <summary>
    /// In the caller's unit of work: moves the intent from <c>Unpaid</c> to <c>Captured</c>. Returns <c>false</c> when
    /// it was not <c>Unpaid</c> (already captured, or closed), and then changes nothing.
    /// </summary>
    Task<bool> CaptureAsync(Guid intentId, CancellationToken ct);

    /// <summary>In the caller's unit of work: the payment state of a booking, or <c>null</c> when it has no intent.</summary>
    Task<PaymentStatusDto?> FindByBookingAsync(Guid bookingId, CancellationToken ct);
}

/// <summary>A payment intent as Booking sees it.</summary>
/// <param name="IntentId">Our id of the intent; also <c>metadata.intent_id</c> at the provider.</param>
/// <param name="BookingId">The booking it pays for.</param>
/// <param name="Amount">Amount in dong (VND has no minor unit).</param>
/// <param name="Currency">Always <c>VND</c>.</param>
/// <param name="Status"><c>Unpaid</c>, <c>Closed</c>, <c>Captured</c>, <c>RefundPending</c> or <c>Refunded</c>.</param>
/// <param name="ClientSecret">What the client gives Stripe.js to pay; <c>null</c> until the provider answered.</param>
public sealed record PaymentIntentDto(
    Guid IntentId,
    Guid BookingId,
    long Amount,
    string Currency,
    string Status,
    string? ClientSecret);

/// <summary>The payment part of a booking as the customer sees it.</summary>
/// <param name="Status">State of the payment intent.</param>
/// <param name="RefundStatus">State of the refund, or <c>null</c> when there is none (refunds come with M2-07).</param>
public sealed record PaymentStatusDto(string Status, string? RefundStatus);
