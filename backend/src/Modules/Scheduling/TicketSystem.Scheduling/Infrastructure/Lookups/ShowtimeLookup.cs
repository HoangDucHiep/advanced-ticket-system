using Dapper;

using TicketSystem.Scheduling.Contracts;
using TicketSystem.Shared.Abstractions.Persistence;

namespace TicketSystem.Scheduling.Infrastructure.Lookups;

/// <summary>
/// The read contract <see cref="IShowtimeLookup"/> (R9), answered with Dapper on the connection and transaction of the
/// unit of work the caller already began.
/// </summary>
internal sealed class ShowtimeLookup(IUnitOfWork unitOfWork) : IShowtimeLookup
{
    // Hand-written (C-20): a read-only projection into a flat DTO with no change tracking, called on the hot path of
    // the seat map and of every hold. Two statements in one round trip: the showtime row, then its prices.
    private const string Sql = """
        SELECT id, owner_id AS OwnerId, status, starts_at AS StartsAt
        FROM scheduling.showtimes
        WHERE id = @showtimeId;

        SELECT seat_type AS SeatType, amount
        FROM scheduling.ticket_prices
        WHERE showtime_id = @showtimeId
        ORDER BY seat_type;
        """;

    public async Task<ShowtimeInfo?> FindAsync(Guid showtimeId, CancellationToken ct)
    {
        using var result = await unitOfWork.Connection.QueryMultipleAsync(
            new CommandDefinition(Sql, new { showtimeId }, unitOfWork.Transaction, cancellationToken: ct));

        var showtime = await result.ReadSingleOrDefaultAsync<ShowtimeRow>();
        if (showtime is null)
        {
            return null;
        }

        var prices = (await result.ReadAsync<SeatTypePriceDto>()).ToList();
        return new ShowtimeInfo(
            showtime.Id, showtime.OwnerId, Enum.Parse<ShowtimeStatusDto>(showtime.Status), showtime.StartsAt, prices);
    }

    private sealed record ShowtimeRow(Guid Id, Guid OwnerId, string Status, DateTimeOffset StartsAt);
}
