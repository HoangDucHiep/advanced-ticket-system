using TicketSystem.Payment.Contracts;

namespace TicketSystem.Payment.Application.Abstractions;

/// <summary>
/// Port for the hand-written SQL on <c>payment.payment_intents</c> (D7, B8). Implemented in Infrastructure on the
/// connection and transaction of the unit of work the caller already began.
/// </summary>
internal interface IPaymentIntentSql
{
    /// <summary>Returns the intent of the booking, making it <c>Unpaid</c> the first time (INV-05). Never calls the provider.</summary>
    Task<PaymentIntentDto> EnsureAsync(Guid bookingId, long amount, CancellationToken ct);

    /// <summary>Returns the intent with this id, or <c>null</c>.</summary>
    Task<PaymentIntentDto?> FindAsync(Guid intentId, CancellationToken ct);

    /// <summary>Returns the intent of the booking, or <c>null</c>.</summary>
    Task<PaymentIntentDto?> FindByBookingAsync(Guid bookingId, CancellationToken ct);

    /// <summary>Moves <c>Unpaid</c> to <c>Captured</c>; <c>false</c> when the intent was in any other state (or is missing).</summary>
    Task<bool> CaptureAsync(Guid intentId, CancellationToken ct);

    /// <summary>
    /// Stores the provider ids on the intent unless they are already stored, and returns the intent as it is now, or
    /// <c>null</c> when it is missing. Two callers that raced to the provider with the same key store the same values.
    /// </summary>
    Task<PaymentIntentDto?> SaveProviderIdsAsync(
        Guid intentId, string providerIntentId, string clientSecret, CancellationToken ct);
}
