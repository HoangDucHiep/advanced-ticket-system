using TicketSystem.Shared.Abstractions.Domain;

namespace TicketSystem.Scheduling.Domain.Movies;

/// <summary>Typed id of a <see cref="Movie"/>.</summary>
internal readonly record struct MovieId(Guid Value) : IEntityId<MovieId>
{
    /// <inheritdoc />
    public static MovieId From(Guid value) => new(value);
}
