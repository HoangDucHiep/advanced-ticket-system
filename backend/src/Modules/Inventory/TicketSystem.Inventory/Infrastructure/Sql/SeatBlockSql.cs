using Dapper;

using TicketSystem.Inventory.Application.Abstractions;
using TicketSystem.Shared.Abstractions.Persistence;

namespace TicketSystem.Inventory.Infrastructure.Sql;

/// <summary>
/// Hand-written SQL that changes the seats between <c>Available</c> and <c>Blocked</c> on the connection and transaction
/// of the unit of work (D7, B8). The condition of the transition is part of the statement, so a seat that a viewer
/// holds at the same moment is never overwritten: the statement only touches a seat that is still in its source state.
/// </summary>
internal sealed class SeatBlockSql(IUnitOfWork unitOfWork) : ISeatBlockSql
{
    // Hand-written because EF would read the seat, check its state in C# and write it back: between the read and the
    // write a hold can change the seat. UPDATE ... WHERE status = source ... RETURNING id is one atomic step and says
    // which seats changed. A Held seat past its time is blockable: its booking can no longer be paid (ADR-0015) and
    // clearing hold_id keeps the CHECK on the hold columns true.
    private const string Block = """
        UPDATE inventory.showtime_seats
        SET status = 'Blocked', hold_id = NULL, held_until = NULL, version = version + 1
        WHERE showtime_id = @showtimeId
          AND id = ANY(@seatIds)
          AND (status = 'Available' OR (status = 'Held' AND held_until <= @now))
        RETURNING id
        """;

    // Hand-written for the same reason as Block: the source state is part of the statement.
    private const string Unblock = """
        UPDATE inventory.showtime_seats
        SET status = 'Available', version = version + 1
        WHERE showtime_id = @showtimeId AND id = ANY(@seatIds) AND status = 'Blocked'
        RETURNING id
        """;

    // Hand-written (C-20): returns only the ids, to tell a seat of another showtime from a seat in the wrong state.
    private const string ExistingSeats = """
        SELECT id FROM inventory.showtime_seats WHERE showtime_id = @showtimeId AND id = ANY(@seatIds)
        """;

    /// <inheritdoc />
    public async Task<IReadOnlyList<Guid>> FindSeatsOfShowtimeAsync(
        Guid showtimeId, IReadOnlyList<Guid> seatIds, CancellationToken ct) =>
        (await unitOfWork.Connection.QueryAsync<Guid>(new CommandDefinition(
            ExistingSeats, new { showtimeId, seatIds = seatIds.ToArray() }, unitOfWork.Transaction, cancellationToken: ct)))
        .ToList();

    /// <inheritdoc />
    public async Task<IReadOnlyList<Guid>> BlockAsync(
        Guid showtimeId, IReadOnlyList<Guid> seatIds, DateTimeOffset now, CancellationToken ct) =>
        (await unitOfWork.Connection.QueryAsync<Guid>(new CommandDefinition(
            Block, new { showtimeId, seatIds = seatIds.ToArray(), now }, unitOfWork.Transaction, cancellationToken: ct)))
        .ToList();

    /// <inheritdoc />
    public async Task<IReadOnlyList<Guid>> UnblockAsync(
        Guid showtimeId, IReadOnlyList<Guid> seatIds, CancellationToken ct) =>
        (await unitOfWork.Connection.QueryAsync<Guid>(new CommandDefinition(
            Unblock, new { showtimeId, seatIds = seatIds.ToArray() }, unitOfWork.Transaction, cancellationToken: ct)))
        .ToList();
}
