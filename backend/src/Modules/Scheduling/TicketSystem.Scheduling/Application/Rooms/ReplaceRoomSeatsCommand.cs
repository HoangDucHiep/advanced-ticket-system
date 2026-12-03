using TicketSystem.Shared.Abstractions.Application;

namespace TicketSystem.Scheduling.Application.Rooms;

/// <summary>Replaces the whole seat layout of a room of the owner.</summary>
public sealed record ReplaceRoomSeatsCommand(Guid OwnerId, Guid RoomId, IReadOnlyList<SeatRequest> Seats)
    : ICommand<RoomResponse>;
