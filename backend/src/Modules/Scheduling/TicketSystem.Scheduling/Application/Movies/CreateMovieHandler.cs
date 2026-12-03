using TicketSystem.Scheduling.Application.Abstractions;
using TicketSystem.Scheduling.Domain.Movies;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Persistence;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Scheduling.Application.Movies;

internal sealed class CreateMovieHandler(
    IUnitOfWork unitOfWork,
    IMovieRepository movieRepository,
    TimeProvider timeProvider
    ) : ICommandHandler<CreateMovieCommand, MovieResponse>
{
    public async Task<Result<MovieResponse>> HandleAsync(CreateMovieCommand command, CancellationToken cancellationToken)
    {
        var movie = Movie.Create(
            command.Title,
            command.Description,
            command.DurationMinutes,
            timeProvider.GetUtcNow()
        );

        await unitOfWork.BeginAsync(cancellationToken);
        movieRepository.Add(movie);
        await movieRepository.SaveChangesAsync(cancellationToken);

        await unitOfWork.CommitAsync(cancellationToken);

        return new MovieResponse(movie.Id.Value, movie.Title, movie.Description, movie.DurationMinutes);
    }
}
