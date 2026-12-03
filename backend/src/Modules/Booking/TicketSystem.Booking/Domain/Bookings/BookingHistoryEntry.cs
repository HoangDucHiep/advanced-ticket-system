namespace TicketSystem.Booking.Domain.Bookings;

/// <summary>
/// One row of the append-only history of a booking (INV-07). A plain class, not an <c>Entity</c>: its key is a
/// database-generated <c>bigint</c> that also gives the insertion order.
/// </summary>
internal sealed class BookingHistoryEntry
{
    internal BookingHistoryEntry(BookingStatus? fromStatus, BookingStatus toStatus, string? reason, DateTimeOffset occurredAt)
    {
        FromStatus = fromStatus;
        ToStatus = toStatus;
        Reason = reason;
        OccurredAt = occurredAt;
    }

    /// <summary>For EF materialization only.</summary>
    private BookingHistoryEntry()
    {
    }

    /// <summary>Gets the insertion-ordered key.</summary>
    public long Id { get; private set; }

    /// <summary>Gets the state before, or <c>null</c> for the first entry.</summary>
    public BookingStatus? FromStatus { get; private set; }

    /// <summary>Gets the state after.</summary>
    public BookingStatus ToStatus { get; private set; }

    /// <summary>Gets why, for example <c>Customer</c> or <c>PaymentSucceeded</c>; <c>null</c> for the first entry.</summary>
    public string? Reason { get; private set; }

    /// <summary>Gets when the change happened.</summary>
    public DateTimeOffset OccurredAt { get; private set; }
}
