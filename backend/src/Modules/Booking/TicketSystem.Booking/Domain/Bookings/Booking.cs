using TicketSystem.Shared.Abstractions.Domain;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Booking.Domain.Bookings;

/// <summary>
/// Aggregate root: the seats one customer holds for one showtime until <see cref="ExpiresAt"/>.
/// It is made before the seats are held, so its checks (INV-03) decide first and the database is touched only for a
/// valid booking. That the seats really are held for it is the job of Inventory, in the same transaction.
/// </summary>
internal sealed class Booking : AggregateRoot<BookingId>
{
    private readonly List<BookingLine> _lines = [];
    private readonly List<BookingHistoryEntry> _history = [];

    private Booking(BookingId id, Guid customerId, Guid showtimeId, DateTimeOffset expiresAt, DateTimeOffset now)
        : base(id)
    {
        CustomerId = customerId;
        ShowtimeId = showtimeId;
        Status = BookingStatus.AwaitingPayment;
        ExpiresAt = expiresAt;
        CreatedAt = now;
    }

    /// <summary>Parameterless constructor for EF materialization only.</summary>
    private Booking()
    {
    }

    /// <summary>Gets the customer who owns the booking (INV-09).</summary>
    public Guid CustomerId { get; private set; }

    /// <summary>Gets the showtime in Scheduling; one column, so a booking never mixes showtimes (INV-01).</summary>
    public Guid ShowtimeId { get; private set; }

    /// <summary>Gets the state.</summary>
    public BookingStatus Status { get; private set; }

    /// <summary>Gets when the hold ends; the source of truth of the hold time.</summary>
    public DateTimeOffset ExpiresAt { get; private set; }

    /// <summary>Gets the sum of the prices of the lines.</summary>
    public long TotalAmount { get; private set; }

    /// <summary>Gets why the booking was cancelled, while <see cref="BookingStatus.Cancelled"/>.</summary>
    public BookingCancelReason? CancelReason { get; private set; }

    /// <summary>Gets when the booking was made.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gets when the booking left <see cref="BookingStatus.AwaitingPayment"/>.</summary>
    public DateTimeOffset? ClosedAt { get; private set; }

    /// <summary>Gets the seats of the booking, ordered by label.</summary>
    public IReadOnlyList<BookingLine> Lines => _lines;

    /// <summary>Gets the history of states, in order.</summary>
    public IReadOnlyList<BookingHistoryEntry> History => _history;

    /// <summary>
    /// Makes an <see cref="BookingStatus.AwaitingPayment"/> booking for these seats. Fails with
    /// <c>BOOKING_TOO_LARGE</c> when the seats weigh more than <see cref="SeatWeight.MaxPerBooking"/> (INV-03).
    /// </summary>
    public static Result<Booking> Hold(
        BookingId id,
        Guid customerId,
        Guid showtimeId,
        IReadOnlyList<SeatToHold> seats,
        DateTimeOffset expiresAt,
        DateTimeOffset now)
    {
        // A booking without seats is a caller bug, not a business outcome: the API refuses an empty list first.
        ArgumentOutOfRangeException.ThrowIfZero(seats.Count);

        var weight = seats.Sum(seat => SeatWeight.Of(seat.SeatType));
        if (weight > SeatWeight.MaxPerBooking)
        {
            return BookingErrors.TooLarge(weight);
        }

        var booking = new Booking(id, customerId, showtimeId, expiresAt, now);
        booking._lines.AddRange(seats
            .OrderBy(seat => seat.Label, StringComparer.Ordinal)
            .Select(seat => new BookingLine(seat.SeatId, seat.Label, seat.SeatType, SeatWeight.Of(seat.SeatType), seat.Price)));
        booking.TotalAmount = seats.Sum(seat => seat.Price);
        booking._history.Add(new BookingHistoryEntry(null, BookingStatus.AwaitingPayment, null, now));
        return booking;
    }
}
