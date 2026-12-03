namespace TicketSystem.Scheduling.Contracts;

/// <summary>
/// Read contract of Scheduling for the modules that sell or manage seats (R9). The implementation lives in
/// Scheduling and reads on the connection of the caller's unit of work, so a caller never touches the
/// <c>scheduling</c> schema itself (D5).
/// </summary>
public interface IShowtimeLookup
{
    /// <summary>Returns what the caller may know about the showtime, or <c>null</c> when it does not exist.</summary>
    Task<ShowtimeInfo?> FindAsync(Guid showtimeId, CancellationToken ct);

    /// <summary>
    /// Same as <see cref="FindAsync"/>, and takes <c>FOR KEY SHARE</c> on the showtime row until the caller's
    /// transaction ends (step 1 of concurrency.md #2). Holds of seats do not block each other, but cancelling the
    /// showtime (<c>FOR UPDATE</c>) waits for them (#14).
    /// </summary>
    Task<ShowtimeInfo?> FindForHoldAsync(Guid showtimeId, CancellationToken ct);

    /// <summary>The movie title and start of each existing showtime among <paramref name="showtimeIds"/>, for lists.</summary>
    Task<IReadOnlyList<ShowtimeHeader>> FindHeadersAsync(IReadOnlyCollection<Guid> showtimeIds, CancellationToken ct);
}

/// <summary>What a list of bookings shows about their showtime.</summary>
public sealed record ShowtimeHeader(Guid ShowtimeId, string MovieTitle, DateTimeOffset StartsAt);

/// <summary>A showtime as other modules see it: who owns it, whether it can be sold, when it starts, what a seat costs.</summary>
public sealed record ShowtimeInfo(
    Guid ShowtimeId,
    Guid OwnerId,
    ShowtimeStatusDto Status,
    DateTimeOffset StartsAt,
    IReadOnlyList<SeatTypePriceDto> Prices);

/// <summary>The price of one seat type on a showtime, in dong. Flat on purpose (ADR-0019).</summary>
public sealed record SeatTypePriceDto(string SeatType, long Amount);

/// <summary>The states of a showtime (state-machines.md), copied by name so the receiver needs no internal type of Scheduling.</summary>
public enum ShowtimeStatusDto
{
    NotOnSale,
    OnSale,
    Cancelled,
}
