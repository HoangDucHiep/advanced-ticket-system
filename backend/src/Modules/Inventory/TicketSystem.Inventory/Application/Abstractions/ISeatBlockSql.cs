namespace TicketSystem.Inventory.Application.Abstractions;

/// <summary>
/// Port for the hand-written SQL that moves seats between <c>Available</c> and <c>Blocked</c> (D7, B8). Implemented in
/// Infrastructure on the connection and transaction of the unit of work; every method returns the ids it touched.
/// </summary>
internal interface ISeatBlockSql
{
    /// <summary>Returns the ids among <paramref name="seatIds"/> that are seats of the showtime.</summary>
    Task<IReadOnlyList<Guid>> FindSeatsOfShowtimeAsync(Guid showtimeId, IReadOnlyList<Guid> seatIds, CancellationToken ct);

    /// <summary>Blocks every seat that is available or has an expired hold; returns the ids that changed.</summary>
    Task<IReadOnlyList<Guid>> BlockAsync(
        Guid showtimeId, IReadOnlyList<Guid> seatIds, DateTimeOffset now, CancellationToken ct);

    /// <summary>Makes every blocked seat available; returns the ids that changed.</summary>
    Task<IReadOnlyList<Guid>> UnblockAsync(Guid showtimeId, IReadOnlyList<Guid> seatIds, CancellationToken ct);
}
