using TicketSystem.Scheduling.Contracts;

namespace TicketSystem.Inventory.Application.Abstractions;

/// <summary>
/// Port for the hand-written SQL that creates and removes the seats of a showtime (D7, B8). Implemented in
/// Infrastructure on the connection and transaction of the unit of work; the Application layer only sees this interface.
/// </summary>
internal interface IShowtimeSeatSql
{
    /// <summary>Inserts one <c>Available</c> seat for every room seat, with ids that grow in room order (BR-22).</summary>
    Task<int> InsertAsync(Guid showtimeId, IReadOnlyList<RoomSeatDto> roomSeats, CancellationToken ct);

    /// <summary>Deletes every seat of the showtime.</summary>
    Task<int> DeleteAsync(Guid showtimeId, CancellationToken ct);
}
