using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using TicketSystem.Booking.Api.Requests;
using TicketSystem.Booking.Application.Bookings;
using TicketSystem.Booking.Application.Holds;
using TicketSystem.IdentityAccess.Contracts;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Results;
using TicketSystem.Shared.Infrastructure.Web;

namespace TicketSystem.Booking.Api;

/// <summary>
/// Holding seats and reading the bookings of the customer who made them (FR-02, FR-10). A booking of someone else is
/// a 404. Route: <c>api</c>, with the action routes below.
/// </summary>
[Route("api")]
[Authorize(Policy = Roles.Customer)]
public sealed class BookingsController(
    ICommandHandler<HoldSeatsCommand, HoldSeatsResponse> holdSeats,
    IQueryHandler<GetMyBookingsQuery, PagedResponse<BookingSummaryResponse>> getMyBookings,
    IQueryHandler<GetBookingQuery, BookingResponse> getBooking,
    ICurrentUser currentUser) : ApiControllerBase
{
    private Guid CallerId =>
        currentUser.UserId ?? throw new InvalidOperationException("The role policy guarantees an authenticated caller.");

    /// <summary>
    /// Holds the seats, all or none: 201, or 400 <c>IDEMPOTENCY_KEY_REQUIRED</c>, 404, 409 <c>SEATS_UNAVAILABLE</c> /
    /// <c>SHOWTIME_STARTED</c>, or 422 (api-contract).
    /// </summary>
    [HttpPost("showtimes/{showtimeId:guid}/bookings")]
    [RequireIdempotencyKey]
    [ProducesResponseType<HoldSeatsResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Hold(Guid showtimeId, HoldSeatsRequest request, CancellationToken ct)
    {
        var result = await holdSeats.HandleAsync(new HoldSeatsCommand(CallerId, showtimeId, request.SeatIds), ct);
        return FromResult(result, booking => Created($"/api/bookings/{booking.BookingId}", booking));
    }

    /// <summary>The bookings of the caller, newest first, paged: 200.</summary>
    [HttpGet("bookings")]
    [ProducesResponseType<PagedResponse<BookingSummaryResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List([FromQuery] ListBookingsRequest request, CancellationToken ct)
    {
        var result = await getMyBookings.HandleAsync(new GetMyBookingsQuery(CallerId, request.Page, request.PageSize), ct);
        return FromResult(result, bookings => Ok(bookings));
    }

    /// <summary>One booking of the caller: 200, or 404 <c>BOOKING_NOT_FOUND</c> (also for someone else's booking).</summary>
    [HttpGet("bookings/{bookingId:guid}")]
    [ProducesResponseType<BookingResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(Guid bookingId, CancellationToken ct)
    {
        var result = await getBooking.HandleAsync(new GetBookingQuery(CallerId, bookingId), ct);
        return FromResult(result, booking => Ok(booking));
    }
}
