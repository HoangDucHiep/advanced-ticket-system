using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using TicketSystem.IdentityAccess.Contracts;
using TicketSystem.Scheduling.Api.Requests;
using TicketSystem.Scheduling.Application.Rooms;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Infrastructure.Web;

namespace TicketSystem.Scheduling.Api;

/// <summary>Rooms and their seat layout, for the theater manager who owns them. Route: <c>api/manager/rooms</c>.</summary>
[Route("api/manager/rooms")]
[Authorize(Policy = Roles.TheaterManager)]
public sealed class RoomsController(
    ICommandHandler<CreateRoomCommand, RoomResponse> createRoom,
    ICommandHandler<ReplaceRoomSeatsCommand, RoomResponse> replaceSeats,
    IQueryHandler<ListMyRoomsQuery, IReadOnlyList<RoomResponse>> listMyRooms,
    ICurrentUser currentUser) : ApiControllerBase
{
    private Guid CallerId =>
        currentUser.UserId ?? throw new InvalidOperationException("The role policy guarantees an authenticated caller.");

    /// <summary>Creates a room owned by the caller: 201, 409 <c>ROOM_NAME_TAKEN</c>, or 422 for a bad seat.</summary>
    [HttpPost]
    [ProducesResponseType<RoomResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateRoomRequest request, CancellationToken ct)
    {
        var result = await createRoom.HandleAsync(new CreateRoomCommand(CallerId, request.Name, request.Seats), ct);
        return FromResult(result, room => StatusCode(StatusCodes.Status201Created, room));
    }

    /// <summary>Lists the rooms of the caller.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<RoomResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var result = await listMyRooms.HandleAsync(new ListMyRoomsQuery(CallerId), ct);
        return FromResult(result, rooms => Ok(rooms));
    }

    /// <summary>Replaces the seat layout: 200, 404 for a room that is not the caller's, or 409 while a showtime is active.</summary>
    [HttpPut("{roomId:guid}/seats")]
    [ProducesResponseType<RoomResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ReplaceSeats(Guid roomId, ReplaceRoomSeatsRequest request, CancellationToken ct)
    {
        var result = await replaceSeats.HandleAsync(new ReplaceRoomSeatsCommand(CallerId, roomId, request.Seats), ct);
        return FromResult(result, room => Ok(room));
    }
}
