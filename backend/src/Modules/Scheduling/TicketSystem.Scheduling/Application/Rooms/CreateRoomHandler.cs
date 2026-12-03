using TicketSystem.Scheduling.Application.Abstractions;
using TicketSystem.Scheduling.Domain.Rooms;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Persistence;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Scheduling.Application.Rooms;

/// <summary>
/// Creates a room. The name check is the unique index, translated by the repository: a read first would
/// not hold when two requests race.
/// </summary>
internal sealed class CreateRoomHandler(IUnitOfWork unitOfWork, IRoomRepository roomRepository, TimeProvider timeProvider)
    : ICommandHandler<CreateRoomCommand, RoomResponse>
{
    public async Task<Result<RoomResponse>> HandleAsync(CreateRoomCommand command, CancellationToken ct)
    {
        var created = Room.Create(
            command.OwnerId, command.Name, [.. command.Seats.Select(seat => seat.ToDraft())], timeProvider.GetUtcNow());
        if (created.IsFailure)
        {
            return created.Error;
        }

        var room = created.Value;
        await unitOfWork.BeginAsync(ct);

        roomRepository.Add(room);
        var saved = await roomRepository.SaveChangesAsync(ct);
        if (saved.IsFailure)
        {
            return saved.Error;
        }
        await unitOfWork.CommitAsync(ct);
        return new RoomResponse(room.Id.Value, room.Name, room.Seats.Count);
    }
}
