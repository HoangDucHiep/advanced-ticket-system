using TicketSystem.Scheduling.Contracts;
using TicketSystem.Scheduling.Domain.Showtimes;
using TicketSystem.Shared.Abstractions.Events;

namespace TicketSystem.Scheduling.Application.Showtimes;

/// <summary>The translation layer for a deleted showtime: nothing to add, only the id travels.</summary>
internal sealed class ShowtimeDeletedTranslator(IEventPublisher events) : IEventHandler<ShowtimeDeletedDomainEvent>
{
    public Task HandleAsync(ShowtimeDeletedDomainEvent @event, CancellationToken ct) =>
        events.PublishAsync(
            new ShowtimeDeletedIntegrationEvent(Guid.CreateVersion7(), @event.OccurredAt, @event.ShowtimeId.Value), ct);
}
