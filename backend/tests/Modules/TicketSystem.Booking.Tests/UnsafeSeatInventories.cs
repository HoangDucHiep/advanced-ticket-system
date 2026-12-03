using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Npgsql;

using TicketSystem.Inventory.Contracts;
using TicketSystem.Shared.Abstractions.Persistence;

namespace TicketSystem.Booking.Tests;

/// <summary>
/// The negative controls of M1-04 (concurrency.md, "Đối chứng âm"): WRONG implementations of <see cref="ISeatInventory"/>
/// that a test puts over the real one, to prove the concurrency tests turn red when the mechanism is wrong. They live in
/// the test project only: no production code reads <c>Concurrency:UnsafeVariant</c>.
/// </summary>
public static class UnsafeSeatInventories
{
    /// <summary>Name of the variant that reads without a lock, then writes without a status condition (#1).</summary>
    public const string ReadThenWriteName = "seat-read-then-write";

    /// <summary>Name of the variant that holds each seat in its own committed transaction (#2).</summary>
    public const string PerSeatTransactionName = "seat-per-transaction";

    /// <summary>Replaces <see cref="ISeatInventory"/> by <see cref="ReadThenWrite"/>.</summary>
    public static void UseReadThenWrite(IServiceCollection services)
    {
        services.RemoveAll<ISeatInventory>();
        services.AddScoped<ISeatInventory, ReadThenWrite>();
    }

    /// <summary>Replaces <see cref="ISeatInventory"/> by <see cref="PerSeatTransaction"/>.</summary>
    public static void UsePerSeatTransaction(IServiceCollection services)
    {
        services.RemoveAll<ISeatInventory>();
        services.AddScoped<ISeatInventory, PerSeatTransaction>();
    }

    internal const string FindSeatsSql = """
        SELECT id, row_label || seat_number::text AS label, seat_type
        FROM inventory.showtime_seats
        WHERE showtime_id = @showtime AND id = ANY(@ids)
        """;

    internal static async Task<IReadOnlyList<SeatForHold>> FindAsync(
        NpgsqlConnection connection, NpgsqlTransaction? transaction, Guid showtimeId, IReadOnlyCollection<Guid> seatIds, CancellationToken ct)
    {
        await using var command = new NpgsqlCommand(FindSeatsSql, connection, transaction);
        command.Parameters.AddWithValue("showtime", showtimeId);
        command.Parameters.AddWithValue("ids", seatIds.ToArray());
        var seats = new List<SeatForHold>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            seats.Add(new SeatForHold(reader.GetGuid(0), reader.GetString(1), reader.GetString(2)));
        }

        return seats;
    }
}

/// <summary>
/// WRONG: checks the seats with a plain read (no lock), pauses so that overlapping requests all read "available", then
/// updates WITHOUT a status condition. Every overlapping request wins the same seat. Uses the connection of the unit of
/// work, so the booking still commits with it.
/// </summary>
internal sealed class ReadThenWrite(IUnitOfWork unitOfWork) : ISeatInventory
{
    public Task<IReadOnlyList<SeatForHold>> FindSeatsAsync(Guid showtimeId, IReadOnlyCollection<Guid> seatIds, CancellationToken ct) =>
        UnsafeSeatInventories.FindAsync(
            (NpgsqlConnection)unitOfWork.Connection, unitOfWork.Transaction as NpgsqlTransaction, showtimeId, seatIds, ct);

    public Task<IReadOnlyList<Guid>> SellAsync(Guid holdId, CancellationToken ct) =>
        throw new NotSupportedException("The negative controls of M1-04 only hold seats; selling is not part of them.");

    public async Task<SeatHoldResult> HoldAsync(
        Guid showtimeId, IReadOnlyCollection<Guid> seatIds, Guid holdId, DateTimeOffset heldUntil, CancellationToken ct)
    {
        var connection = (NpgsqlConnection)unitOfWork.Connection;
        var transaction = unitOfWork.Transaction as NpgsqlTransaction;

        List<Guid> unavailable = [];
        await using (var read = new NpgsqlCommand(
            """
            SELECT id FROM inventory.showtime_seats
            WHERE id = ANY(@ids) AND NOT (status = 'Available' OR (status = 'Held' AND held_until <= now()))
            ORDER BY id
            """,
            connection, transaction))
        {
            read.Parameters.AddWithValue("ids", seatIds.ToArray());
            await using var reader = await read.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                unavailable.Add(reader.GetGuid(0));
            }
        }

        if (unavailable.Count > 0)
        {
            return new SeatHoldResult(unavailable);
        }

        // The window between the check and the write: every overlapping request is past its check before any writes.
        await using (var pause = new NpgsqlCommand("SELECT pg_sleep(1)", connection, transaction))
        {
            await pause.ExecuteNonQueryAsync(ct);
        }

        await using var write = new NpgsqlCommand(
            """
            UPDATE inventory.showtime_seats
            SET status = 'Held', hold_id = @hold, held_until = @until, version = version + 1
            WHERE id = ANY(@ids)
            """,
            connection, transaction);
        write.Parameters.AddWithValue("hold", holdId);
        write.Parameters.AddWithValue("until", heldUntil.ToUniversalTime());
        write.Parameters.AddWithValue("ids", seatIds.ToArray());
        await write.ExecuteNonQueryAsync(ct);
        return new SeatHoldResult([]);
    }
}

/// <summary>
/// WRONG: holds each seat (conditional UPDATE, correct per seat) on its own connection and transaction, committed at
/// once, and goes on after a failure. A request that loses one seat returns its unavailable ids but leaves the seats it
/// already took held with a <c>hold_id</c> that no booking has: orphans.
/// </summary>
internal sealed class PerSeatTransaction(IUnitOfWork unitOfWork, IConfiguration configuration) : ISeatInventory
{
    public Task<IReadOnlyList<SeatForHold>> FindSeatsAsync(Guid showtimeId, IReadOnlyCollection<Guid> seatIds, CancellationToken ct) =>
        UnsafeSeatInventories.FindAsync(
            (NpgsqlConnection)unitOfWork.Connection, unitOfWork.Transaction as NpgsqlTransaction, showtimeId, seatIds, ct);

    public Task<IReadOnlyList<Guid>> SellAsync(Guid holdId, CancellationToken ct) =>
        throw new NotSupportedException("The negative controls of M1-04 only hold seats; selling is not part of them.");

    public async Task<SeatHoldResult> HoldAsync(
        Guid showtimeId, IReadOnlyCollection<Guid> seatIds, Guid holdId, DateTimeOffset heldUntil, CancellationToken ct)
    {
        var unavailable = new List<Guid>();
        foreach (var seat in seatIds.Order())
        {
            await using var connection = new NpgsqlConnection(configuration.GetConnectionString("Postgres"));
            await connection.OpenAsync(ct);
            await using var transaction = await connection.BeginTransactionAsync(ct);
            await using var update = new NpgsqlCommand(
                """
                UPDATE inventory.showtime_seats
                SET status = 'Held', hold_id = @hold, held_until = @until, version = version + 1
                WHERE id = @seat AND (status = 'Available' OR (status = 'Held' AND held_until <= now()))
                """,
                connection, transaction);
            update.Parameters.AddWithValue("hold", holdId);
            update.Parameters.AddWithValue("until", heldUntil.ToUniversalTime());
            update.Parameters.AddWithValue("seat", seat);
            if (await update.ExecuteNonQueryAsync(ct) == 0)
            {
                unavailable.Add(seat);
            }

            await transaction.CommitAsync(ct);
        }

        return new SeatHoldResult(unavailable);
    }
}
