using TicketSystem.Shared.Abstractions.Domain;

namespace TicketSystem.Scheduling.Domain.Rooms;

/// <summary>Typed id of a <see cref="RoomSeat"/>.</summary>
internal readonly record struct RoomSeatId(Guid Value) : IEntityId<RoomSeatId>
{
    /// <inheritdoc />
    public static RoomSeatId From(Guid value) => new(value);
}
