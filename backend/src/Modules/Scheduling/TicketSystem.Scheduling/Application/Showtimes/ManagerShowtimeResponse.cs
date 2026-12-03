namespace TicketSystem.Scheduling.Application.Showtimes;

/// <summary>A showtime in the list of the theater manager who owns it, in any state.</summary>
public sealed record ManagerShowtimeResponse(
    Guid Id,
    Guid MovieId,
    string MovieTitle,
    Guid RoomId,
    string RoomName,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string Status);
