using TicketSystem.Shared.Abstractions.Events;

namespace TicketSystem.Booking.Contracts;

/// <summary>
/// A booking became <c>Paid</c> (R6). Carries everything a ticket needs, so the receiver reads nothing of Booking.
/// Delivered inside the transaction that marks the booking paid: one ticket per seat, or no change at all.
/// </summary>
public sealed record BookingPaidIntegrationEvent(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid BookingId,
    Guid CustomerId,
    Guid ShowtimeId,
    IReadOnlyList<PaidSeatDto> Seats) : IIntegrationEvent;

/// <summary>A seat of a paid booking. Flat on purpose.</summary>
/// <param name="ShowtimeSeatId">Id of the showtime seat.</param>
/// <param name="SeatLabel">Label printed on the ticket, for example <c>D7</c>.</param>
public sealed record PaidSeatDto(Guid ShowtimeSeatId, string SeatLabel);
