using TicketSystem.Scheduling.Application.Abstractions;
using TicketSystem.Scheduling.Domain.Showtimes;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Persistence;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Scheduling.Application.Showtimes;

/// <summary>
/// Changes the time and the prices.
/// A new time can overlap another showtime, so the exclusion constraint is translated here too.
/// The seats of the showtime do not change: it keeps its room.
/// </summary>
internal sealed class UpdateShowtimeHandler(
    IUnitOfWork unitOfWork,
    IRoomRepository rooms,
    IMovieRepository movies,
    IShowtimeRepository showtimes,
    TimeProvider time)
    : ICommandHandler<UpdateShowtimeCommand, ShowtimeResponse>
{
    public async Task<Result<ShowtimeResponse>> HandleAsync(UpdateShowtimeCommand command, CancellationToken ct)
    {
        await unitOfWork.BeginAsync(ct);

        var showtime = await showtimes.GetOwnedAsync(ShowtimeId.From(command.ShowtimeId), command.OwnerId, ct);
        if (showtime is null)
        {
            return ShowtimeErrors.NotFound;
        }

        var room = await rooms.GetOwnedForUpdateAsync(showtime.RoomId, command.OwnerId, ct);
        var movie = await movies.GetAsync(showtime.MovieId, ct);
        if (room is null || movie is null)
        {
            return ShowtimeErrors.NotFound;
        }

        var rescheduled = showtime.Reschedule(
            movie,
            room,
            command.StartsAt,
            command.EndsAt,
            [.. command.Prices.Select(price => price.ToDraft())],
            time.GetUtcNow());
        if (rescheduled.IsFailure)
        {
            return rescheduled.Error;
        }

        var saved = await showtimes.SaveChangesAsync(ct);
        if (saved.IsFailure)
        {
            return saved.Error;
        }

        await unitOfWork.CommitAsync(ct);
        return new ShowtimeResponse(showtime.Id.Value, showtime.Status.ToString(), room.Seats.Count);
    }
}
