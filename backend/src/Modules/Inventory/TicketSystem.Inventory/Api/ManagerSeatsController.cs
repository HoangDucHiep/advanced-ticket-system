using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using TicketSystem.IdentityAccess.Contracts;
using TicketSystem.Inventory.Api.Requests;
using TicketSystem.Inventory.Application.SeatManagement;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Infrastructure.Web;

namespace TicketSystem.Inventory.Api;

/// <summary>
/// Seat counts and seat blocking of a showtime, for its owner or an administrator (FR-20, FR-23). A showtime of
/// someone else is a 404. Route: <c>api/manager/showtimes/{showtimeId}</c>.
/// </summary>
[Route("api/manager/showtimes/{showtimeId:guid}")]
[Authorize(Policy = Roles.TheaterManagerOrAdministrator)]
public sealed class ManagerSeatsController(
    IQueryHandler<GetAvailabilityQuery, AvailabilityResponse> getAvailability,
    ICommandHandler<BlockSeatsCommand, BlockedSeatsResponse> blockSeats,
    ICommandHandler<UnblockSeatsCommand, UnblockedSeatsResponse> unblockSeats,
    ICurrentUser currentUser) : ApiControllerBase
{
    private Guid CallerId =>
        currentUser.UserId ?? throw new InvalidOperationException("The role policy guarantees an authenticated caller.");

    /// <summary>The four counts: 200, or 404 when the showtime is not the caller's.</summary>
    [HttpGet("availability")]
    [ProducesResponseType<AvailabilityResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Availability(Guid showtimeId, CancellationToken ct)
    {
        var result = await getAvailability.HandleAsync(
            new GetAvailabilityQuery(CallerId, await IsAdministratorAsync(ct), showtimeId), ct);
        return FromResult(result, availability => Ok(availability));
    }

    /// <summary>Blocks the seats, all or none: 200, 404, 409 <c>SEATS_NOT_BLOCKABLE</c> / <c>SHOWTIME_CANCELLED</c>, or 422.</summary>
    [HttpPost("seats/block")]
    [ProducesResponseType<BlockedSeatsResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Block(Guid showtimeId, SeatIdsRequest request, CancellationToken ct)
    {
        var result = await blockSeats.HandleAsync(
            new BlockSeatsCommand(CallerId, await IsAdministratorAsync(ct), showtimeId, request.SeatIds), ct);
        return FromResult(result, blocked => Ok(blocked));
    }

    /// <summary>Makes blocked seats available, all or none: 200, 404, 409 <c>SEATS_NOT_UNBLOCKABLE</c> / <c>SHOWTIME_CANCELLED</c>, or 422.</summary>
    [HttpPost("seats/unblock")]
    [ProducesResponseType<UnblockedSeatsResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Unblock(Guid showtimeId, SeatIdsRequest request, CancellationToken ct)
    {
        var result = await unblockSeats.HandleAsync(
            new UnblockSeatsCommand(CallerId, await IsAdministratorAsync(ct), showtimeId, request.SeatIds), ct);
        return FromResult(result, unblocked => Ok(unblocked));
    }

    private async Task<bool> IsAdministratorAsync(CancellationToken ct) =>
        await currentUser.GetRoleAsync(ct) == Roles.Administrator;
}
