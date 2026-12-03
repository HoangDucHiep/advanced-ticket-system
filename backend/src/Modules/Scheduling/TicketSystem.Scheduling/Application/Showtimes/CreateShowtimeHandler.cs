using TicketSystem.Scheduling.Application.Abstractions;
using TicketSystem.Scheduling.Domain.Movies;
using TicketSystem.Scheduling.Domain.Rooms;
using TicketSystem.Scheduling.Domain.Showtimes;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Events;
using TicketSystem.Shared.Abstractions.Persistence;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Scheduling.Application.Showtimes;

/// <summary>
/// Creates a showtime.
/// The room row is locked first, so showtimes of one room are created one at a time and the layout cannot be replaced until the commit.
/// The seats of the showtime come from the event published before the commit: if Inventory fails, nothing is committed.
/// The overlap check is the exclusion constraint, translated by the repository; the lock only keeps concurrent creators from deadlocking
/// on it.
/// </summary>
internal sealed class CreateShowtimeHandler(
    IUnitOfWork unitOfWork,
    IRoomRepository rooms,
    IMovieRepository movies,
    IShowtimeRepository showtimes,
    IEventPublisher events,
    TimeProvider time)
    : ICommandHandler<CreateShowtimeCommand, ShowtimeResponse>
{
    public async Task<Result<ShowtimeResponse>> HandleAsync(CreateShowtimeCommand command, CancellationToken ct)
    {
        await unitOfWork.BeginAsync(ct);

        var room = await rooms.GetOwnedForUpdateAsync(RoomId.From(command.RoomId), command.OwnerId, ct);
        if (room is null)
        {
            return RoomErrors.NotFound;
        }

        var movie = await movies.GetAsync(MovieId.From(command.MovieId), ct);
        if (movie is null)
        {
            return MovieErrors.NotFound;
        }

        var created = Showtime.Create(
            movie,
            room,
            command.StartsAt,
            command.EndsAt,
            [.. command.Prices.Select(price => price.ToDraft())],
            time.GetUtcNow());
        if (created.IsFailure)
        {
            return created.Error;
        }

        var showtime = created.Value;
        showtimes.Add(showtime);
        var saved = await showtimes.SaveChangesAsync(ct);
        if (saved.IsFailure)
        {
            return saved.Error;
        }

        foreach (var domainEvent in showtime.DequeueDomainEvents())
        {
            await events.PublishAsync(domainEvent, ct);
        }

        await unitOfWork.CommitAsync(ct);
        return new ShowtimeResponse(showtime.Id.Value, showtime.Status.ToString(), room.Seats.Count);
    }
}
