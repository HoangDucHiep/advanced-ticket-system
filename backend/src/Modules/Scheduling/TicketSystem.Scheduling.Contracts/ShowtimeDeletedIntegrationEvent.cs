using TicketSystem.Shared.Abstractions.Events;

namespace TicketSystem.Scheduling.Contracts;

/// <summary>A showtime that was not on sale has been deleted. Its seats must go with it, in the same transaction.</summary>
public sealed record ShowtimeDeletedIntegrationEvent(Guid EventId, DateTimeOffset OccurredAt, Guid ShowtimeId)
    : IIntegrationEvent;
