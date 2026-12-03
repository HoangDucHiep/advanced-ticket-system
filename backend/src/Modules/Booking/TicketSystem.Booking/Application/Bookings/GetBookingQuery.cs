using TicketSystem.Shared.Abstractions.Application;

namespace TicketSystem.Booking.Application.Bookings;

/// <summary>Reads one booking of the caller; someone else's booking is as missing as an unknown one (FR-10).</summary>
public sealed record GetBookingQuery(Guid CustomerId, Guid BookingId) : IQuery<BookingResponse>;
