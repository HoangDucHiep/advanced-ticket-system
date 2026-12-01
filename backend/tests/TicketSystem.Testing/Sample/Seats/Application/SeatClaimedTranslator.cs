using TicketSystem.Shared.Abstractions.Events;
using TicketSystem.Testing.Sample.Seats.Contracts;
using TicketSystem.Testing.Sample.Seats.Domain;

namespace TicketSystem.Testing.Sample.Seats.Application;

/// <summary>The translation layer (B13): turns the private domain event of the module into its public contract.</summary>
internal sealed class SeatClaimedTranslator(IEventPublisher events) : IEventHandler<SeatClaimedDomainEvent>
{
    public Task HandleAsync(SeatClaimedDomainEvent @event, CancellationToken cancellationToken) =>
        events.PublishAsync(
            new SeatClaimedIntegrationEvent(
                Guid.CreateVersion7(), @event.OccurredAt, @event.SeatId.Value, @event.Label, @event.UserId),
            cancellationToken);
}
