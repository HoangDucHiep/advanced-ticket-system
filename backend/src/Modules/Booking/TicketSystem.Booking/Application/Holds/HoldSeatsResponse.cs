namespace TicketSystem.Booking.Application.Holds;

/// <summary>The booking just made.</summary>
public sealed record HoldSeatsResponse(
    Guid BookingId,
    string Status,
    DateTimeOffset ExpiresAt,
    IReadOnlyList<BookingLineResponse> Lines,
    long TotalAmount);

/// <summary>One seat of a booking with its fixed price.</summary>
public sealed record BookingLineResponse(Guid SeatId, string Label, string SeatType, long Price);
