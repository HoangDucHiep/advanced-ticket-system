using TicketSystem.Inventory.Application.Abstractions;
using TicketSystem.Scheduling.Contracts;
using TicketSystem.Shared.Abstractions.Events;

namespace TicketSystem.Inventory.Application.SeatGeneration;

/// <summary>
/// Deletes the seats of a showtime that was deleted before it went on sale, so none was ever held or sold.
/// It runs inside the transaction of the deletion and does not commit.
/// </summary>
internal sealed class DeleteShowtimeSeatsHandler(IShowtimeSeatSql seatSql)
    : IEventHandler<ShowtimeDeletedIntegrationEvent>
{
    public Task HandleAsync(ShowtimeDeletedIntegrationEvent @event, CancellationToken ct) =>
        seatSql.DeleteAsync(@event.ShowtimeId, ct);
}
