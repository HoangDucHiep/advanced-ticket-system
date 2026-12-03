namespace TicketSystem.Booking.Domain.Bookings;

/// <summary>
/// One seat of a booking with its price fixed when the booking was made (INV-02). Identified by its booking and seat.
/// The label and type are copies, so a ticket can be issued without asking Inventory again.
/// </summary>
internal sealed record BookingLine(Guid ShowtimeSeatId, string SeatLabel, string SeatType, short SeatWeight, long Price);
