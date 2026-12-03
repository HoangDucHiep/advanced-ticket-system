using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Scheduling.Domain.Movies;

/// <summary>Error codes of the movie aggregate.</summary>
internal static class MovieErrors
{
    public static Error NotFound { get; } = new()
    {
        Code = "MOVIE_NOT_FOUND",
        Title = "The movie does not exist.",
        Action = "Pick a movie from the catalog.",
        Type = ErrorType.NotFound
    };
}
