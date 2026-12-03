using TicketSystem.Shared.Abstractions.Domain;

namespace TicketSystem.Scheduling.Domain.Showtimes;

/// <summary>Raised by <see cref="Showtime"/> when a showtime that was not on sale is deleted. Stays inside Scheduling.</summary>
internal sealed record ShowtimeDeletedDomainEvent(ShowtimeId ShowtimeId, DateTimeOffset OccurredAt) : IDomainEvent;
