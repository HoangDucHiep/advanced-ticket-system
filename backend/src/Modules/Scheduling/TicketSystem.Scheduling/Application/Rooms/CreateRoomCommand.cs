using TicketSystem.Shared.Abstractions.Application;

namespace TicketSystem.Scheduling.Application.Rooms;

/// <summary>Creates a room, with its seats, for a theater manager.</summary>
public sealed record CreateRoomCommand(Guid OwnerId, string Name, IReadOnlyList<SeatRequest> Seats)
    : ICommand<RoomResponse>;
