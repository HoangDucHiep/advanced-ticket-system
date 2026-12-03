using TicketSystem.Scheduling.Domain.Showtimes;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Scheduling.Application.Abstractions;

/// <summary>Loads and saves the <see cref="Showtime"/> aggregate. Reads need an active unit of work.</summary>
internal interface IShowtimeRepository
{
    /// <summary>Loads a showtime with its prices if it belongs to this owner, or <c>null</c>.</summary>
    Task<Showtime?> GetOwnedAsync(ShowtimeId id, Guid ownerId, CancellationToken ct);

    /// <summary>Tracks a new showtime; nothing is written until <see cref="SaveChangesAsync"/>.</summary>
    void Add(Showtime showtime);

    /// <summary>Tracks the deletion of the showtime and its prices.</summary>
    void Remove(Showtime showtime);

    /// <summary>
    /// Writes the tracked changes. A showtime that overlaps another one of the room, buffer included, fails here, not
    /// before, and comes back as <c>SHOWTIME_OVERLAP</c>. The caller commits afterwards.
    /// </summary>
    Task<Result> SaveChangesAsync(CancellationToken ct);
}
