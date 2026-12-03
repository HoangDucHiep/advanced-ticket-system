using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using TicketSystem.IdentityAccess.Contracts;
using TicketSystem.Scheduling.Api.Requests;
using TicketSystem.Scheduling.Application.Showtimes;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Results;
using TicketSystem.Shared.Infrastructure.Web;

namespace TicketSystem.Scheduling.Api;

/// <summary>
/// Showtimes of the theater manager who owns the room (FR-21, FR-22, FR-32). A showtime of someone else is a 404.
/// Route: <c>api/manager/showtimes</c>.
/// </summary>
[Route("api/manager/showtimes")]
[Authorize(Policy = Roles.TheaterManager)]
public sealed class ShowtimesController(
    ICommandHandler<CreateShowtimeCommand, ShowtimeResponse> createShowtime,
    ICommandHandler<UpdateShowtimeCommand, ShowtimeResponse> updateShowtime,
    ICommandHandler<DeleteShowtimeCommand, Guid> deleteShowtime,
    ICommandHandler<OpenSaleCommand, ShowtimeStatusResponse> openSale,
    IQueryHandler<ListManagerShowtimesQuery, PagedResponse<ManagerShowtimeResponse>> listShowtimes,
    ICurrentUser currentUser) : ApiControllerBase
{
    private Guid CallerId =>
        currentUser.UserId ?? throw new InvalidOperationException("The role policy guarantees an authenticated caller.");

    /// <summary>Lists the showtimes of the caller, filtered by start time and status, paged: 200.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResponse<ManagerShowtimeResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List([FromQuery] ListManagerShowtimesRequest request, CancellationToken ct)
    {
        var result = await listShowtimes.HandleAsync(
            new ListManagerShowtimesQuery(
                CallerId, request.From, request.To, request.Status, request.Page, request.PageSize),
            ct);
        return FromResult(result, showtimes => Ok(showtimes));
    }

    /// <summary>Creates a showtime that is not on sale and generates its seats: 201, or 404 / 409 / 422 (api-contract).</summary>
    [HttpPost]
    [ProducesResponseType<ShowtimeResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateShowtimeRequest request, CancellationToken ct)
    {
        var result = await createShowtime.HandleAsync(
            new CreateShowtimeCommand(
                CallerId, request.MovieId, request.RoomId, request.StartsAt, request.EndsAt, request.Prices),
            ct);
        return FromResult(result, showtime => StatusCode(StatusCodes.Status201Created, showtime));
    }

    /// <summary>Changes the time and prices while the showtime is not on sale: 200, or 409 <c>SHOWTIME_NOT_EDITABLE</c>.</summary>
    [HttpPut("{showtimeId:guid}")]
    [ProducesResponseType<ShowtimeResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(Guid showtimeId, UpdateShowtimeRequest request, CancellationToken ct)
    {
        var result = await updateShowtime.HandleAsync(
            new UpdateShowtimeCommand(CallerId, showtimeId, request.StartsAt, request.EndsAt, request.Prices), ct);
        return FromResult(result, showtime => Ok(showtime));
    }

    /// <summary>Deletes a showtime that is not on sale, with its seats: 204, or 409 <c>SHOWTIME_NOT_EDITABLE</c>.</summary>
    [HttpDelete("{showtimeId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid showtimeId, CancellationToken ct)
    {
        var result = await deleteShowtime.HandleAsync(new DeleteShowtimeCommand(CallerId, showtimeId), ct);
        return FromResult(result, _ => NoContent());
    }

    /// <summary>Puts the showtime on sale: 200, or 409 <c>SHOWTIME_NOT_EDITABLE</c> / <c>SHOWTIME_STARTED</c>.</summary>
    [HttpPost("{showtimeId:guid}/open-sale")]
    [ProducesResponseType<ShowtimeStatusResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> OpenSale(Guid showtimeId, CancellationToken ct)
    {
        var result = await openSale.HandleAsync(new OpenSaleCommand(CallerId, showtimeId), ct);
        return FromResult(result, showtime => Ok(showtime));
    }
}
