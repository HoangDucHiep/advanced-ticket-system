using TicketSystem.Shared.Abstractions.Domain;

namespace TicketSystem.Ticketing.Domain.Tickets;

/// <summary>
/// Aggregate root: the right of one customer to one seat of one showtime (INV-01: one seat, one ticket). A ticket exists
/// only after its booking is paid (INV-02), because it is only made inside the transaction that marks the booking paid.
/// It has no state column: whether it was used is told by a row in <c>check_ins</c> (M2-09).
/// </summary>
internal sealed class Ticket : AggregateRoot<TicketId>
{
    private Ticket(
        TicketId id,
        Guid bookingId,
        Guid customerId,
        Guid showtimeId,
        Guid showtimeSeatId,
        string seatLabel,
        DateTimeOffset issuedAt)
        : base(id)
    {
        BookingId = bookingId;
        CustomerId = customerId;
        ShowtimeId = showtimeId;
        ShowtimeSeatId = showtimeSeatId;
        SeatLabel = seatLabel;
        IssuedAt = issuedAt;
    }

    /// <summary>For EF materialization only.</summary>
    private Ticket()
    {
    }

    /// <summary>Gets the paid booking, in Booking. No foreign key: another schema.</summary>
    public Guid BookingId { get; private set; }

    /// <summary>Gets the owner, copied from the paid booking (INV-07).</summary>
    public Guid CustomerId { get; private set; }

    /// <summary>Gets the showtime, copied from the paid booking.</summary>
    public Guid ShowtimeId { get; private set; }

    /// <summary>Gets the seat of the showtime, in Inventory; unique, so a seat has at most one ticket.</summary>
    public Guid ShowtimeSeatId { get; private set; }

    /// <summary>Gets the label printed on the ticket, copied so the gate staff read it without any other module.</summary>
    public string SeatLabel { get; private set; } = null!;

    /// <summary>Gets when the ticket was issued; it is part of the QR code.</summary>
    public DateTimeOffset IssuedAt { get; private set; }

    /// <summary>Issues the ticket for one seat of a paid booking.</summary>
    public static Ticket Issue(
        TicketId id,
        Guid bookingId,
        Guid customerId,
        Guid showtimeId,
        Guid showtimeSeatId,
        string seatLabel,
        DateTimeOffset issuedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(seatLabel);
        return new Ticket(id, bookingId, customerId, showtimeId, showtimeSeatId, seatLabel, issuedAt);
    }
}
