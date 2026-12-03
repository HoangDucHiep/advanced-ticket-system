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
    private const string ShowtimeStatement = """
        SELECT id, owner_id AS OwnerId, status, starts_at AS StartsAt
        FROM scheduling.showtimes
        WHERE id = @showtimeId
        """;

    private const string PricesStatement = """
        SELECT seat_type AS SeatType, amount
        FROM scheduling.ticket_prices
        WHERE showtime_id = @showtimeId
        ORDER BY seat_type
        """;

    private const string Sql = $"""
        {ShowtimeStatement};

        {PricesStatement}
        """;

    // Hand-written (C-20): EF has no FOR KEY SHARE. Step 1 of concurrency.md #2: the lock lets any number of holds
    // read the showtime together, and makes cancelling it (FOR UPDATE, #14) wait until they commit. FOR KEY SHARE
    // belongs to the first SELECT only; the prices statement stays unlocked.
    private const string SqlForHold = $"""
        {ShowtimeStatement}
        FOR KEY SHARE;

        {PricesStatement}
        """;

    // Hand-written (C-20): a join of two tables into a flat DTO for lists of bookings; one round trip for any number
    // of showtimes, with no change tracking and no Include.
    private const string HeadersSql = """
        SELECT s.id AS ShowtimeId, m.title AS MovieTitle, s.starts_at AS StartsAt
        FROM scheduling.showtimes s
        JOIN scheduling.movies m ON m.id = s.movie_id
        WHERE s.id = ANY(@showtimeIds)
        """;

    public Task<ShowtimeInfo?> FindAsync(Guid showtimeId, CancellationToken ct) => ReadAsync(Sql, showtimeId, ct);

    public Task<ShowtimeInfo?> FindForHoldAsync(Guid showtimeId, CancellationToken ct) =>
        ReadAsync(SqlForHold, showtimeId, ct);

    public async Task<IReadOnlyList<ShowtimeHeader>> FindHeadersAsync(
        IReadOnlyCollection<Guid> showtimeIds, CancellationToken ct)
    {
        var headers = await unitOfWork.Connection.QueryAsync<ShowtimeHeader>(new CommandDefinition(
            HeadersSql, new { showtimeIds = showtimeIds.ToArray() }, unitOfWork.Transaction, cancellationToken: ct));
        return headers.ToList();
    }

    private async Task<ShowtimeInfo?> ReadAsync(string sql, Guid showtimeId, CancellationToken ct)
    {
        using var result = await unitOfWork.Connection.QueryMultipleAsync(
            new CommandDefinition(sql, new { showtimeId }, unitOfWork.Transaction, cancellationToken: ct));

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
