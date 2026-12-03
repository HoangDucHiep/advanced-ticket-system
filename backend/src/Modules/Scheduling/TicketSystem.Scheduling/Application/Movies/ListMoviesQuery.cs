using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Scheduling.Application.Movies;

/// <summary>Lists the movies that have at least one showtime on sale that has not started (BR-29), soonest first.</summary>
public sealed record ListMoviesQuery(int Page, int PageSize) : IQuery<PagedResponse<MovieSummaryResponse>>;
