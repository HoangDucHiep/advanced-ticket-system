using Dapper;

using TicketSystem.Inventory.Domain.ShowtimeSeats;
using TicketSystem.Scheduling.Contracts;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Persistence;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Inventory.Application.SeatMap;

/// <summary>
/// Read side (B8, D9): the seat map is built here because only Inventory may know both the seat states and, through
/// <see cref="IShowtimeLookup"/>, the prices. There is no cache yet; M3 measures this version first.
/// </summary>
internal sealed class GetSeatMapHandler(IUnitOfWork unitOfWork, IShowtimeLookup showtimes, TimeProvider time)
    : IQueryHandler<GetSeatMapQuery, SeatMapResponse>
{
    // Hand-written (C-20): the hottest read of the system, projected into a flat DTO with no change tracking; EF would
    // materialize an entity per seat. A Held seat whose time has passed is shown as Available (ADR-0015) without
    // waiting for anyone to release it, and Blocked seats are left out (BR-11). The prefix of the unique index
    // (showtime_id, room_seat_id) serves the filter. No index on status: it is the hottest column to write.
    private const string Sql = """
        SELECT id,
               row_label AS Row,
               seat_number AS Number,
               seat_type AS SeatType,
               CASE WHEN status = 'Held' AND held_until <= @now THEN 'Available' ELSE status END AS Status
        FROM inventory.showtime_seats
        WHERE showtime_id = @showtimeId AND status <> 'Blocked'
        ORDER BY row_label, seat_number
        """;

    public async Task<Result<SeatMapResponse>> HandleAsync(GetSeatMapQuery query, CancellationToken ct)
    {
        await unitOfWork.BeginAsync(ct);
        var now = time.GetUtcNow();

        // FR-34: a showtime that is not on sale or has started is the same 404 as one that does not exist.
        var showtime = await showtimes.FindAsync(query.ShowtimeId, ct);
        if (showtime is not { Status: ShowtimeStatusDto.OnSale } || showtime.StartsAt <= now)
        {
            return ShowtimeSeatErrors.ShowtimeNotFound;
        }

        var rows = (await unitOfWork.Connection.QueryAsync<SeatRow>(
            new CommandDefinition(Sql, new { showtimeId = query.ShowtimeId, now }, unitOfWork.Transaction, cancellationToken: ct)))
            .ToList();

        var prices = showtime.Prices.ToDictionary(price => price.SeatType, price => price.Amount);
        var seats = rows
            .Select(row => new SeatResponse(
                row.Id, row.Row, row.Number, $"{row.Row}{row.Number}", row.SeatType, prices[row.SeatType], row.Status))
            .ToList();

        return new SeatMapResponse(
            showtime.ShowtimeId,
            showtime.StartsAt,
            seats.Count(seat => seat.Status == nameof(SeatStatus.Available)),
            seats,
            now);
    }

    private sealed record SeatRow(Guid Id, string Row, int Number, string SeatType, string Status);
}
