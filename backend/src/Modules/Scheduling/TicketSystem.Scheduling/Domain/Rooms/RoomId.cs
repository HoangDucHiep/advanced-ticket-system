using TicketSystem.Shared.Abstractions.Domain;

namespace TicketSystem.Scheduling.Domain.Rooms;

/// <summary>Typed id of a <see cref="Movie"/>.</summary>
internal readonly record struct RoomId(Guid Value) : IEntityId<RoomId>
{
    /// <inheritdoc />
    public static RoomId From(Guid value) => new(value);
}
