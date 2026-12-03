using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Booking.Application.Bookings;

/// <summary>Lists the bookings of one customer, newest first (FR-10).</summary>
public sealed record GetMyBookingsQuery(Guid CustomerId, int Page, int PageSize)
    : IQuery<PagedResponse<BookingSummaryResponse>>;
