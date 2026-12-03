using TicketSystem.Inventory.Domain.ShowtimeSeats;
using TicketSystem.Scheduling.Contracts;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Inventory.Application.SeatManagement;

/// <summary>Who may manage the seats of a showtime (R9: the owner of the showtime is read from Scheduling).</summary>
internal static class ShowtimeAccess
{
    /// <summary>
    /// Returns the showtime when it exists and the caller owns it or is an administrator. A showtime of someone else
    /// is the same <c>404</c> as a missing one: a <c>403</c> would tell a stranger that the id exists (FR-32).
    /// </summary>
    public static async Task<Result<ShowtimeInfo>> FindManageableAsync(
        IShowtimeLookup showtimes, Guid showtimeId, Guid callerId, bool isAdministrator, CancellationToken ct)
    {
        var showtime = await showtimes.FindAsync(showtimeId, ct);
        return showtime is null || (!isAdministrator && showtime.OwnerId != callerId)
            ? ShowtimeSeatErrors.ShowtimeNotFound
            : showtime;
    }
}
