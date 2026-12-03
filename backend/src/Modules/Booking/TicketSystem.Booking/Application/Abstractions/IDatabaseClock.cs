namespace TicketSystem.Booking.Application.Abstractions;

/// <summary>
/// Port that reads <c>now()</c> of the database inside the transaction of the unit of work. The hold time and the
/// start of the showtime are compared with the same clock that stamps <c>held_until</c> (B10), so they cannot drift
/// from each other.
/// </summary>
internal interface IDatabaseClock
{
    /// <summary>Returns the start time of the current transaction, as the database sees it.</summary>
    Task<DateTimeOffset> GetNowAsync(CancellationToken ct);
}
