namespace TicketSystem.Scheduling.Application.Movies;

/// <summary>A movie in the public list, with the start of its next showtime on sale.</summary>
public sealed record MovieSummaryResponse(Guid Id, string Title, int DurationMinutes, DateTimeOffset NextShowtimeAt);
