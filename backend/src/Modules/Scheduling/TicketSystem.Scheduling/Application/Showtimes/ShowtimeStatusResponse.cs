namespace TicketSystem.Scheduling.Application.Showtimes;

/// <summary>A showtime after a change of state.</summary>
public sealed record ShowtimeStatusResponse(Guid Id, string Status);
