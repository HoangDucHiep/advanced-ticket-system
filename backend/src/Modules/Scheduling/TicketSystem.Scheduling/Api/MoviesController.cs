using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using TicketSystem.IdentityAccess.Contracts;
using TicketSystem.Scheduling.Api.Requests;
using TicketSystem.Scheduling.Application.Movies;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Infrastructure.Web;

namespace TicketSystem.Scheduling.Api;

/// <summary>The movie catalog, written by administrators only.
/// Route: <c>api/admin/movies</c>.
/// </summary>
[Route("api/admin/movies")]
[Authorize(Policy = Roles.Administrator)]
public sealed class MoviesController(
    ICommandHandler<CreateMovieCommand, MovieResponse> createMovie,
    ICommandHandler<UpdateMovieCommand, MovieResponse> updateMovie) : ApiControllerBase
{
    /// <summary>Adds a movie: 201.</summary>
    [HttpPost]
    [ProducesResponseType<MovieResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(SaveMovieRequest request, CancellationToken ct)
    {
        var result = await createMovie.HandleAsync(
            new CreateMovieCommand(request.Title, request.Description, request.DurationMinutes), ct);
        return FromResult(result, movie => StatusCode(StatusCodes.Status201Created, movie));
    }

    /// <summary>Replaces the details of a movie: 200, or 404 <c>MOVIE_NOT_FOUND</c>.</summary>
    [HttpPut("{movieId:guid}")]
    [ProducesResponseType<MovieResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(Guid movieId, SaveMovieRequest request, CancellationToken ct)
    {
        var result = await updateMovie.HandleAsync(
            new UpdateMovieCommand(movieId, request.Title, request.Description, request.DurationMinutes), ct);
        return FromResult(result, movie => Ok(movie));
    }
}
