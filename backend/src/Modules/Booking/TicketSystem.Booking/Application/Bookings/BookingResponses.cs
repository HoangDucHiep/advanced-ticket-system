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

/// <summary>One booking with its seats and, once the customer started paying, its payment.</summary>
public sealed record BookingResponse(
    Guid BookingId,
    BookingShowtimeResponse Showtime,
    string Status,
    DateTimeOffset ExpiresAt,
    DateTimeOffset CreatedAt,
    IReadOnlyList<BookingLineResponse> Lines,
    long TotalAmount,
    BookingPaymentStatusResponse? Payment);

/// <summary>The payment of a booking as the customer sees it.</summary>
/// <param name="Status">State of the payment intent.</param>
/// <param name="RefundStatus">State of the refund, or <c>null</c> when there is none.</param>
public sealed record BookingPaymentStatusResponse(string Status, string? RefundStatus);
