namespace TicketSystem.Scheduling.Application.Showtimes;

/// <summary>A showtime as the API shows it, with the number of seats generated for it.</summary>
public sealed record ShowtimeResponse(Guid Id, string Status, int SeatCount);
