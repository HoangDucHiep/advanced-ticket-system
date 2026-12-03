using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using TicketSystem.IdentityAccess.Contracts;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Infrastructure.Web;
using TicketSystem.Ticketing.Application.Tickets;

namespace TicketSystem.Ticketing.Api;

/// <summary>The tickets of a paid booking of the customer who owns it (FR-17). Route: <c>api</c>, with the action route below.</summary>
[Route("api")]
[Authorize(Policy = Roles.Customer)]
public sealed class TicketsController(
    IQueryHandler<GetBookingTicketsQuery, TicketsResponse> getTickets,
    ICurrentUser currentUser) : ApiControllerBase
{
    private Guid CallerId =>
        currentUser.UserId ?? throw new InvalidOperationException("The role policy guarantees an authenticated caller.");

    /// <summary>
    /// The tickets of the booking, ordered by seat label: 200, or 404 <c>BOOKING_NOT_FOUND</c> when the booking does not
    /// exist, is someone else's or is not paid (api-contract).
    /// </summary>
    [HttpGet("bookings/{bookingId:guid}/tickets")]
    [ProducesResponseType<TicketsResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(Guid bookingId, CancellationToken ct)
    {
        var result = await getTickets.HandleAsync(new GetBookingTicketsQuery(CallerId, bookingId), ct);
        return FromResult(result, tickets => Ok(tickets));
    }
}
