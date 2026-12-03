using TicketSystem.Scheduling.Domain.Rooms;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Scheduling.Application.Abstractions;

/// <summary>Loads and saves the <see cref="Room"/> aggregate. Reads need an active unit of work.</summary>
internal interface IRoomRepository
{
    /// <summary>
    /// Loads a room of this owner with its seats and locks its row until the transaction ends (<c>FOR UPDATE</c>).
    /// Whoever changes the layout or the schedule of a room goes through here, so those changes happen one at a time.
    /// Returns <c>null</c> for a room that does not exist or belongs to someone else.
    /// </summary>
    Task<Room?> GetOwnedForUpdateAsync(RoomId id, Guid ownerId, CancellationToken ct);

    /// <summary>Returns whether the room has a showtime that is not cancelled and has not ended yet.</summary>
    Task<bool> HasActiveShowtimesAsync(RoomId id, DateTimeOffset now, CancellationToken ct);

    /// <summary>Tracks a new room; nothing is written until <see cref="SaveChangesAsync"/>.</summary>
    void Add(Room room);

    /// <summary>
    /// Writes the tracked changes. A second room with the same name for the same owner fails here and comes back as
    /// <c>ROOM_NAME_TAKEN</c>. The caller commits afterwards.
    /// </summary>
    Task<Result> SaveChangesAsync(CancellationToken ct);
}
