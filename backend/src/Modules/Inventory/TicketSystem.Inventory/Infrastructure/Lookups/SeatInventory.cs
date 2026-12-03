using Dapper;

using TicketSystem.Inventory.Contracts;
using TicketSystem.Shared.Abstractions.Persistence;

namespace TicketSystem.Inventory.Infrastructure.Lookups;

/// <summary>
/// The contract <see cref="ISeatInventory"/> (R3), answered with hand-written SQL on the connection and transaction of
/// the unit of work the caller already began, so the hold commits or rolls back with the booking that owns it.
/// </summary>
internal sealed class SeatInventory(IUnitOfWork unitOfWork) : ISeatInventory
{
    // Hand-written (C-20, data-model "Câu SQL tay" #1). Step 2 of concurrency.md #2: no lock, because the label and
    // the type of a seat never change. A projection into a flat DTO with the label built in the database.
    private const string FindSeatsSql = """
        SELECT id AS SeatId, row_label || seat_number AS Label, seat_type AS SeatType
        FROM inventory.showtime_seats
        WHERE showtime_id = @showtimeId AND id = ANY(@seatIds)
        """;

    // Hand-written (C-20, data-model "Câu SQL tay" #1). Step 4 of concurrency.md #2 (and #3): EF cannot lock rows in
    // a chosen order. ORDER BY id FOR UPDATE takes the row locks in ascending id, the global lock order, so two
    // holds of overlapping seats queue up instead of deadlocking. Whether a seat can be taken is decided in the
    // database against now(), the same clock that stamps held_until: a Held seat past its time is taken over
    // (ADR-0015).
    private const string LockSeatsSql = """
        SELECT id AS SeatId,
               (status = 'Available' OR (status = 'Held' AND held_until <= now())) AS Takeable
        FROM inventory.showtime_seats
        WHERE showtime_id = @showtimeId AND id = ANY(@seatIds)
        ORDER BY id
        FOR UPDATE
        """;

    // Hand-written (C-20, data-model "Câu SQL tay" #1). Step 5b.1 of concurrency.md #1/#2: the source state is part
    // of the statement, so it is the condition and not an earlier read that decides. EF's ExecuteUpdate returns a
    // row count, not RETURNING. The rows are already locked by LockSeatsSql, so it must change exactly n rows.
    private const string HoldSeatsSql = """
        UPDATE inventory.showtime_seats
        SET status = 'Held', hold_id = @holdId, held_until = @heldUntil, version = version + 1
        WHERE showtime_id = @showtimeId
          AND id = ANY(@seatIds)
          AND (status = 'Available' OR (status = 'Held' AND held_until <= now()))
        RETURNING id
        """;

    // Hand-written (C-20, data-model "Câu SQL tay" #2, concurrency.md #7 step 3a): Held -> Sold by hold_id in one
    // conditional statement. EF's ExecuteUpdate returns a row count, not the ids that changed. hold_id and status are
    // both in the WHERE, so a seat that another booking took over (a different hold_id) or that is no longer Held is
    // never sold for this hold (R3). hold_id and held_until are cleared because the CHECK ck_showtime_seats_hold
    // allows them only on a Held seat; version moves the seat map cache forward. The seats are locked in ascending id
    // order first (concurrency.md, global lock order, rule 4): the booking row locked by the caller does not keep the
    // other writers away, because a new hold (HoldAsync) or a block may take a Held seat whose held_until has just
    // passed without touching bookings. A plain UPDATE locks rows in scan order; against HoldAsync's ORDER BY id that
    // could deadlock on a booking of two seats or more.
    private const string SellSeatsSql = """
        UPDATE inventory.showtime_seats AS seat
        SET status = 'Sold', hold_id = NULL, held_until = NULL, version = seat.version + 1
        FROM (
            SELECT id
            FROM inventory.showtime_seats
            WHERE hold_id = @holdId AND status = 'Held'
            ORDER BY id
            FOR UPDATE
        ) AS locked
        WHERE seat.id = locked.id AND seat.hold_id = @holdId AND seat.status = 'Held'
        RETURNING seat.id
        """;

    /// <inheritdoc />
    public async Task<IReadOnlyList<SeatForHold>> FindSeatsAsync(
        Guid showtimeId, IReadOnlyCollection<Guid> seatIds, CancellationToken ct)
    {
        var seats = await unitOfWork.Connection.QueryAsync<SeatForHold>(new CommandDefinition(
            FindSeatsSql,
            new { showtimeId, seatIds = seatIds.ToArray() },
            unitOfWork.Transaction,
            cancellationToken: ct));
        return seats.ToList();
    }

    /// <inheritdoc />
    public async Task<SeatHoldResult> HoldAsync(
        Guid showtimeId,
        IReadOnlyCollection<Guid> seatIds,
        Guid holdId,
        DateTimeOffset heldUntil,
        CancellationToken ct)
    {
        var ids = seatIds.ToArray();

        var locked = (await unitOfWork.Connection.QueryAsync<LockedSeat>(new CommandDefinition(
            LockSeatsSql, new { showtimeId, seatIds = ids }, unitOfWork.Transaction, cancellationToken: ct))).ToList();

        // Rows come back in lock order, which is ascending id. A requested id with no row is not a seat of the
        // showtime any more (the caller checked it at step 2): it is unavailable too.
        var unavailable = locked.Where(seat => !seat.Takeable).Select(seat => seat.SeatId)
            .Concat(ids.Except(locked.Select(seat => seat.SeatId)).Order())
            .ToList();
        if (unavailable.Count > 0)
        {
            return new SeatHoldResult(unavailable);
        }

        var held = (await unitOfWork.Connection.QueryAsync<Guid>(new CommandDefinition(
            HoldSeatsSql,
            new { showtimeId, seatIds = ids, holdId, heldUntil },
            unitOfWork.Transaction,
            cancellationToken: ct))).ToList();

        // Cannot happen: the rows are locked and were all takeable. A different count is a bug, and the exception
        // rolls the whole unit of work back instead of committing a partial hold.
        if (held.Count != ids.Length)
        {
            throw new InvalidOperationException(
                $"Held {held.Count} of {ids.Length} locked seats of showtime {showtimeId}.");
        }

        return new SeatHoldResult([]);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Guid>> SellAsync(Guid holdId, CancellationToken ct)
    {
        var sold = await unitOfWork.Connection.QueryAsync<Guid>(new CommandDefinition(
            SellSeatsSql, new { holdId }, unitOfWork.Transaction, cancellationToken: ct));
        return [.. sold.Order()];
    }

    private sealed record LockedSeat(Guid SeatId, bool Takeable);
}
