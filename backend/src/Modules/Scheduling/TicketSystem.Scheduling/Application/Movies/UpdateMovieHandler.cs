using TicketSystem.Scheduling.Application.Abstractions;
using TicketSystem.Scheduling.Domain.Movies;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Persistence;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Scheduling.Application.Movies;

internal sealed class UpdateMovieHandler(
    IUnitOfWork unitOfWork,
    IMovieRepository movieRepository) : ICommandHandler<UpdateMovieCommand, MovieResponse>
{
    public async Task<Result<MovieResponse>> HandleAsync(UpdateMovieCommand command, CancellationToken cancellationToken)
    {
        await unitOfWork.BeginAsync(cancellationToken);

        var movie = await movieRepository.GetAsync(new(command.MovieId), cancellationToken);
        if (movie is null)
        {
            return MovieErrors.NotFound;
        }

        movie.Update(
            command.Title,
            command.Description,
            command.DurationMinutes
        );
        await movieRepository.SaveChangesAsync(cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        return new MovieResponse(movie.Id.Value, movie.Title, movie.Description, movie.DurationMinutes);
    }
}
