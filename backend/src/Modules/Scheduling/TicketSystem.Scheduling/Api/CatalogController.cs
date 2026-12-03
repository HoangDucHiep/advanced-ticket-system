using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using TicketSystem.Scheduling.Api.Requests;
using TicketSystem.Scheduling.Application.Movies;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Results;
using TicketSystem.Shared.Infrastructure.Web;

namespace TicketSystem.Scheduling.Api;

/// <summary>What a viewer can watch: movies with a showtime on sale and those showtimes (FR-11, FR-12). No login. Route: <c>api/movies</c>.</summary>
[Route("api/movies")]
[AllowAnonymous]
public sealed class CatalogController(
    IQueryHandler<ListMoviesQuery, PagedResponse<MovieSummaryResponse>> listMovies,
    IQueryHandler<ListMovieShowtimesQuery, MovieShowtimesResponse> listShowtimes) : ApiControllerBase
{
    /// <summary>Movies with at least one showtime on sale that has not started, paged: 200.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResponse<MovieSummaryResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List([FromQuery] PageRequest request, CancellationToken ct)
    {
        var result = await listMovies.HandleAsync(new ListMoviesQuery(request.Page, request.PageSize), ct);
        return FromResult(result, movies => Ok(movies));
    }

    /// <summary>Showtimes on sale of one movie: 200, or 404 <c>MOVIE_NOT_FOUND</c>.</summary>
    [HttpGet("{movieId:guid}/showtimes")]
    [ProducesResponseType<MovieShowtimesResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Showtimes(Guid movieId, CancellationToken ct)
    {
        var result = await listShowtimes.HandleAsync(new ListMovieShowtimesQuery(movieId), ct);
        return FromResult(result, showtimes => Ok(showtimes));
    }
}
