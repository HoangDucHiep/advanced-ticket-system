namespace TicketSystem.Scheduling.Domain.Showtimes;

/// <summary>A price as the caller wrote it, before the showtime has checked it. The seat type is still text.</summary>
internal sealed record PriceDraft(string SeatType, long Amount);
