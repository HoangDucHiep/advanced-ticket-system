using TicketSystem.Inventory.Application.Abstractions;
using TicketSystem.Scheduling.Contracts;
using TicketSystem.Shared.Abstractions.Events;

namespace TicketSystem.Inventory.Application.SeatGeneration;

/// <summary>
/// Generates one <c>Available</c> seat of the showtime for every seat of its room. 
/// It runs inside the transaction of the showtime: it does not commit, and if it throws the showtime is not created either.
/// </summary>
internal sealed class GenerateShowtimeSeatsHandler(IShowtimeSeatSql seatSql)
    : IEventHandler<ShowtimeCreatedIntegrationEvent>
{
    public Task HandleAsync(ShowtimeCreatedIntegrationEvent @event, CancellationToken ct) =>
        seatSql.InsertAsync(@event.ShowtimeId, @event.Seats, ct);
}
