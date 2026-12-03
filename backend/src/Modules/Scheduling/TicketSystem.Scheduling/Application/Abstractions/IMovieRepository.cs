using TicketSystem.Scheduling.Domain.Movies;

namespace TicketSystem.Scheduling.Application.Abstractions;

/// <summary>Loads and saves the <see cref="Movie"/> aggregate. Reads need an active unit of work.</summary>
internal interface IMovieRepository
{
    /// <summary>Loads the movie, or <c>null</c>.</summary>
    Task<Movie?> GetAsync(MovieId id, CancellationToken ct);

    /// <summary>Tracks a new movie; nothing is written until <see cref="SaveChangesAsync"/>.</summary>
    void Add(Movie movie);

    /// <summary>Writes the tracked changes. The caller commits afterwards.</summary>
    Task SaveChangesAsync(CancellationToken ct);
}
