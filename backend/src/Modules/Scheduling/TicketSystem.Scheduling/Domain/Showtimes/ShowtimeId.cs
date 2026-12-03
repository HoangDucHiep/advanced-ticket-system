using TicketSystem.Shared.Abstractions.Domain;

namespace TicketSystem.Scheduling.Domain.Showtimes;

/// <summary>Typed id of a <see cref="Showtime"/>.</summary>
internal readonly record struct ShowtimeId(Guid Value) : IEntityId<ShowtimeId>
{
    /// <inheritdoc />
    public static ShowtimeId From(Guid value) => new(value);
}
