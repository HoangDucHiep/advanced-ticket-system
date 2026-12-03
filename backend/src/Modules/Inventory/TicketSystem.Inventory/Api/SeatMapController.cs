using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using TicketSystem.Inventory.Application.SeatMap;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Infrastructure.Web;

namespace TicketSystem.Inventory.Api;

/// <summary>The seat map of a showtime, for any viewer (FR-13). Route: <c>api/showtimes/{showtimeId}/seats</c>.</summary>
[Route("api/showtimes/{showtimeId:guid}/seats")]
[AllowAnonymous]
public sealed class SeatMapController(IQueryHandler<GetSeatMapQuery, SeatMapResponse> getSeatMap) : ApiControllerBase
{
    /// <summary>The seats with their state and price: 200, or 404 when the showtime is not on sale or has started.</summary>
    [HttpGet]
    [ProducesResponseType<SeatMapResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(Guid showtimeId, CancellationToken ct)
    {
        var result = await getSeatMap.HandleAsync(new GetSeatMapQuery(showtimeId), ct);
        return FromResult(result, map => Ok(map));
    }
}
