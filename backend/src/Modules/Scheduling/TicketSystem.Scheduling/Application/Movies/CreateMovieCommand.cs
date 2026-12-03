using TicketSystem.Shared.Abstractions.Application;

namespace TicketSystem.Scheduling.Application.Movies;

/// <summary>Adds a movie to the catalog.</summary>
public sealed record CreateMovieCommand(string Title, string? Description, int DurationMinutes)
    : ICommand<MovieResponse>;
