using TicketSystem.Shared.Abstractions.Domain;

namespace TicketSystem.Testing.Sample.Seats.Domain;

/// <summary>Typed id of a <see cref="Seat"/>.</summary>
public readonly record struct SeatId(Guid Value) : IEntityId<SeatId>
{
    /// <inheritdoc />
    public static SeatId From(Guid value) => new(value);
}
