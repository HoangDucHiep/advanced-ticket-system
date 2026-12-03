using TicketSystem.Shared.Abstractions.Application;

namespace TicketSystem.Scheduling.Application.Movies;

/// <summary>Replaces the details of a movie.</summary>
public sealed record UpdateMovieCommand(Guid MovieId, string Title, string? Description, int DurationMinutes)
    : ICommand<MovieResponse>;
