using TicketSystem.Shared.Abstractions.Domain;

namespace TicketSystem.Inventory.Domain.ShowtimeSeats;

/// <summary>Typed id of a <see cref="ShowtimeSeat"/>. Its order is the order in which seats are locked.</summary>
internal readonly record struct ShowtimeSeatId(Guid Value) : IEntityId<ShowtimeSeatId>
{
    /// <inheritdoc />
    public static ShowtimeSeatId From(Guid value) => new(value);
}
