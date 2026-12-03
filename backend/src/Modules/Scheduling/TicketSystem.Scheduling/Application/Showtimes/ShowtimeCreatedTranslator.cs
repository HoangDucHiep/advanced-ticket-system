using Dapper;

using TicketSystem.Scheduling.Contracts;
using TicketSystem.Scheduling.Domain.Showtimes;
using TicketSystem.Shared.Abstractions.Events;
using TicketSystem.Shared.Abstractions.Persistence;

namespace TicketSystem.Scheduling.Application.Showtimes;

/// <summary>
/// The translation layer: turns the private <see cref="ShowtimeCreatedDomainEvent"/> into the public
/// <see cref="ShowtimeCreatedIntegrationEvent"/>, enriched with the seats of the room, which the showtime does not
/// hold. It runs inside the transaction of the use case, after the showtime was saved, so it reads the layout that
/// the room lock protects.
/// </summary>
internal sealed class ShowtimeCreatedTranslator(IUnitOfWork unitOfWork, IEventPublisher events)
    : IEventHandler<ShowtimeCreatedDomainEvent>
{
    // Hand-written (C-20): a read-only projection into the flat event DTO. EF would bring a DbContext into the
    // Application layer, which must not depend on Infrastructure (B8). Ordered by id so the seats of the showtime
    // are generated in room order (BR-22).
    private const string RoomSeats = """
        SELECT id AS RoomSeatId, row_label AS RowLabel, seat_number AS SeatNumber, seat_type AS SeatType
        FROM scheduling.room_seats
        WHERE room_id = @roomId
        ORDER BY id
        """;

    public async Task HandleAsync(ShowtimeCreatedDomainEvent @event, CancellationToken ct)
    {
        var seats = (await unitOfWork.Connection.QueryAsync<RoomSeatDto>(new CommandDefinition(
            RoomSeats, new { roomId = @event.RoomId.Value }, unitOfWork.Transaction, cancellationToken: ct))).ToList();

        await events.PublishAsync(
            new ShowtimeCreatedIntegrationEvent(Guid.CreateVersion7(), @event.OccurredAt, @event.ShowtimeId.Value, seats),
            ct);
    }
}
