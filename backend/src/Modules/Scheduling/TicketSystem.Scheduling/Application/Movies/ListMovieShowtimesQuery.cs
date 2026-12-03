using TicketSystem.Shared.Abstractions.Application;

namespace TicketSystem.Scheduling.Application.Movies;

/// <summary>Lists the showtimes of a movie that are on sale and have not started, by start time (FR-12, FR-34).</summary>
public sealed record ListMovieShowtimesQuery(Guid MovieId) : IQuery<MovieShowtimesResponse>;
