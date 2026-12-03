using TicketSystem.Scheduling.Application.Abstractions;
using TicketSystem.Scheduling.Domain.Rooms;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Persistence;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Scheduling.Application.Rooms;

/// <summary>
/// Replaces the seat layout:
/// lock the room row, check that no showtime is active, replace, commit.
/// Holding the lock until the commit is what makes the check hold against a showtime that
/// is being created at the same moment.
/// </summary>
internal sealed class ReplaceRoomSeatsHandler(IUnitOfWork unitOfWork, IRoomRepository rooms, TimeProvider time)
    : ICommandHandler<ReplaceRoomSeatsCommand, RoomResponse>
{
    public async Task<Result<RoomResponse>> HandleAsync(ReplaceRoomSeatsCommand command, CancellationToken ct)
    {
        await unitOfWork.BeginAsync(ct);

        var room = await rooms.GetOwnedForUpdateAsync(RoomId.From(command.RoomId), command.OwnerId, ct);
        if (room is null)
        {
            return RoomErrors.NotFound;
        }

        if (await rooms.HasActiveShowtimesAsync(room.Id, time.GetUtcNow(), ct))
        {
            return RoomErrors.HasActiveShowtimes;
        }

        var replaced = room.ReplaceSeats([.. command.Seats.Select(seat => seat.ToDraft())]);
        if (replaced.IsFailure)
        {
            return replaced.Error;
        }

        var saved = await rooms.SaveChangesAsync(ct);
        if (saved.IsFailure)
        {
            return saved.Error;
        }

        await unitOfWork.CommitAsync(ct);
        return new RoomResponse(room.Id.Value, room.Name, room.Seats.Count);
    }
}
