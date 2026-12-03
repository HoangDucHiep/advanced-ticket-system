using TicketSystem.Booking.Application.Holds;

namespace TicketSystem.Booking.Application.Bookings;

/// <summary>The showtime of a booking as a customer sees it.</summary>
public sealed record BookingShowtimeResponse(Guid Id, string MovieTitle, DateTimeOffset StartsAt);

/// <summary>One booking in the list of the caller's bookings.</summary>
public sealed record BookingSummaryResponse(
    Guid BookingId,
    BookingShowtimeResponse Showtime,
    string Status,
    DateTimeOffset ExpiresAt,
    long TotalAmount,
    int SeatCount);

/// <summary>One booking with its seats. No payment yet (M1-05).</summary>
public sealed record BookingResponse(
    Guid BookingId,
    BookingShowtimeResponse Showtime,
    string Status,
    DateTimeOffset ExpiresAt,
    DateTimeOffset CreatedAt,
    IReadOnlyList<BookingLineResponse> Lines,
    long TotalAmount);
