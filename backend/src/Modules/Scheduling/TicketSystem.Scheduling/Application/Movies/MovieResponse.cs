namespace TicketSystem.Scheduling.Application.Movies;

/// <summary>A movie as the API shows it.</summary>
public sealed record MovieResponse(Guid Id, string Title, string? Description, int DurationMinutes);
