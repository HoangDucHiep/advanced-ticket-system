using TicketSystem.Shared.Abstractions.Application;

namespace TicketSystem.Scheduling.Application.Rooms;

/// <summary>Lists the rooms of one owner, by name.</summary>
public sealed record ListMyRoomsQuery(Guid OwnerId) : IQuery<IReadOnlyList<RoomResponse>>;
