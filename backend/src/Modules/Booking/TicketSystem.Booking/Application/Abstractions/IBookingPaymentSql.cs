namespace TicketSystem.Booking.Application.Abstractions;

/// <summary>
/// Port for the hand-written SQL of paying a booking (D7, B8): reading what the payment endpoint needs, and the
/// conditional <c>-&gt; Paid</c> step of a payment that succeeded. Implemented in Infrastructure on the connection and
/// transaction of the unit of work the caller already began.
/// </summary>
internal interface IBookingPaymentSql
{
    /// <summary>The booking of the customer as the payment endpoint judges it, or <c>null</c> when it is not theirs or missing.</summary>
    Task<BookingForPayment?> FindForPaymentAsync(Guid bookingId, Guid customerId, CancellationToken ct);

    /// <summary>
    /// <c>AwaitingPayment -&gt; Paid</c> (concurrency.md #7, step 3). Only wins while the hold lasts and the booking was not
    /// already closed; returns the owner and the showtime, or <c>null</c> when it did not win.
    /// </summary>
    Task<PaidBooking?> MarkPaidAsync(Guid bookingId, CancellationToken ct);

    /// <summary>Appends the history entry of the step <c>AwaitingPayment -&gt; Paid</c> (INV-07).</summary>
    Task AddPaidHistoryAsync(Guid bookingId, CancellationToken ct);

    /// <summary>The seats of the booking with their labels, ordered by label (ordinal).</summary>
    Task<IReadOnlyList<PaidLine>> GetLinesAsync(Guid bookingId, CancellationToken ct);
}

/// <summary>A booking as the payment endpoint needs it. <paramref name="Elapsed"/> is decided by the database clock.</summary>
internal sealed record BookingForPayment(string Status, long TotalAmount, bool Elapsed);

/// <summary>The owner and the showtime of a booking that just became paid.</summary>
internal sealed record PaidBooking(Guid CustomerId, Guid ShowtimeId);

/// <summary>A seat of a paid booking.</summary>
internal sealed record PaidLine(Guid ShowtimeSeatId, string SeatLabel);
