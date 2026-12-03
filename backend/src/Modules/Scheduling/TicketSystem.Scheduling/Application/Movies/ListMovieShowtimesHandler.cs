using Dapper;

using TicketSystem.Scheduling.Domain.Movies;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Persistence;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Scheduling.Application.Movies;

/// <summary>Read side (B8): three statements in one round trip, assembled into the nested DTO.</summary>
internal sealed class ListMovieShowtimesHandler(IUnitOfWork unitOfWork, TimeProvider time)
    : IQueryHandler<ListMovieShowtimesQuery, MovieShowtimesResponse>
{
    // Hand-written (C-20): one round trip for the movie, its showtimes and their prices. EF would send one query per
    // Include or a cartesian product, and the page is public. The showtime filter is the one of the partial index on
    // OnSale showtimes; prices are read with the same filter so a price of another showtime never comes back.
    private const string Sql = """
        SELECT id, title, description, duration_minutes AS DurationMinutes
        FROM scheduling.movies
        WHERE id = @movieId;

        SELECT s.id, s.starts_at AS StartsAt, s.ends_at AS EndsAt, r.name AS RoomName
        FROM scheduling.showtimes s
        JOIN scheduling.rooms r ON r.id = s.room_id
        WHERE s.movie_id = @movieId AND s.status = 'OnSale' AND s.starts_at > @now
        ORDER BY s.starts_at, s.id;

        SELECT p.showtime_id AS ShowtimeId, p.seat_type AS SeatType, p.amount
        FROM scheduling.ticket_prices p
        JOIN scheduling.showtimes s ON s.id = p.showtime_id
        WHERE s.movie_id = @movieId AND s.status = 'OnSale' AND s.starts_at > @now
        ORDER BY p.seat_type;
        """;

    public async Task<Result<MovieShowtimesResponse>> HandleAsync(ListMovieShowtimesQuery query, CancellationToken ct)
    {
        await unitOfWork.BeginAsync(ct);

        using var result = await unitOfWork.Connection.QueryMultipleAsync(new CommandDefinition(
            Sql, new { movieId = query.MovieId, now = time.GetUtcNow() }, unitOfWork.Transaction, cancellationToken: ct));

        var movie = await result.ReadSingleOrDefaultAsync<MovieResponse>();
        if (movie is null)
        {
            return MovieErrors.NotFound;
        }

        var showtimes = (await result.ReadAsync<ShowtimeRow>()).ToList();
        var prices = (await result.ReadAsync<PriceRow>()).ToLookup(price => price.ShowtimeId);

        return new MovieShowtimesResponse(
            movie,
            [.. showtimes.Select(showtime => new MovieShowtimeResponse(
                showtime.Id,
                showtime.StartsAt,
                showtime.EndsAt,
                showtime.RoomName,
                [.. prices[showtime.Id].Select(price => new PriceResponse(price.SeatType, price.Amount))]))]);
    }

    private sealed record ShowtimeRow(Guid Id, DateTimeOffset StartsAt, DateTimeOffset EndsAt, string RoomName);

    private sealed record PriceRow(Guid ShowtimeId, string SeatType, long Amount);
}
