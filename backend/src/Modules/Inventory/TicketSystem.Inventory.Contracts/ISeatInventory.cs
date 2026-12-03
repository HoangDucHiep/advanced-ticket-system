namespace TicketSystem.Inventory.Contracts;

/// <summary>
/// What Booking may ask of the seats of a showtime (R3). Both calls run on the connection and transaction of the
/// caller's unit of work, so the hold and the booking that owns it commit or roll back together (ADR-0008). The SQL
/// stays in Inventory: Booking never touches the <c>inventory</c> schema (D5).
/// </summary>
public interface ISeatInventory
{
    /// <summary>
    /// Step 2 of concurrency.md #2: the seats among <paramref name="seatIds"/> that belong to the showtime, with their
    /// label and type (server data, never the client's). No lock: label and type never change. An id that is missing
    /// from the result does not belong to the showtime.
    /// </summary>
    Task<IReadOnlyList<SeatForHold>> FindSeatsAsync(
        Guid showtimeId, IReadOnlyCollection<Guid> seatIds, CancellationToken ct);

    /// <summary>
    /// Steps 4 and 5b.1 of concurrency.md #2: locks the seats in ascending id order, then holds all of them or none.
    /// A seat that is neither <c>Available</c> nor <c>Held</c> past its time is unavailable; when any is, nothing is
    /// written and the result lists them. <paramref name="holdId"/> and <paramref name="heldUntil"/> are opaque to
    /// Inventory (R3): the caller passes the booking id and its expiry.
    /// </summary>
    Task<SeatHoldResult> HoldAsync(
        Guid showtimeId,
        IReadOnlyCollection<Guid> seatIds,
        Guid holdId,
        DateTimeOffset heldUntil,
        CancellationToken ct);

    /// <summary>
    /// Payment succeeded (concurrency.md #7, step 3a): every seat <c>Held</c> by <paramref name="holdId"/> becomes
    /// <c>Sold</c>, its hold cleared and its version bumped. Only seats held by exactly that hold change, so a seat
    /// taken over by another booking is never sold (R3). Returns the ids of the seats sold, in ascending order.
    /// </summary>
    Task<IReadOnlyList<Guid>> SellAsync(Guid holdId, CancellationToken ct);
}

/// <summary>A seat of a showtime as Booking needs it to build a booking line.</summary>
/// <param name="SeatId">Id of the showtime seat.</param>
/// <param name="Label">Row label followed by seat number, for example <c>D7</c>.</param>
/// <param name="SeatType"><c>Standard</c>, <c>VIP</c> or <c>Couple</c>.</param>
public sealed record SeatForHold(Guid SeatId, string Label, string SeatType);

/// <summary>Outcome of a hold: empty <see cref="UnavailableSeatIds"/> means every seat is now held.</summary>
public sealed record SeatHoldResult(IReadOnlyList<Guid> UnavailableSeatIds)
{
    /// <summary>Gets whether every requested seat was held.</summary>
    public bool Succeeded => UnavailableSeatIds.Count == 0;
}
