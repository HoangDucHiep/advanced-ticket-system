using TicketSystem.Booking.Contracts;
using TicketSystem.Shared.Abstractions.Domain;
using TicketSystem.Shared.Abstractions.Events;
using TicketSystem.Ticketing.Application.Abstractions;
using TicketSystem.Ticketing.Domain.Tickets;

namespace TicketSystem.Ticketing.Application.Tickets;

/// <summary>
/// Issues one ticket per seat when a booking becomes paid (R6, concurrency.md #7). It runs inside the transaction of the
/// webhook, so the tickets exist if and only if the booking is paid.
/// Written with EF Core, not by hand: the tickets are plain inserts of a new aggregate, nothing contends for them, and
/// one <c>SaveChanges</c> sends all the rows in a single batch. The unique <c>showtime_seat_id</c> is not an expected
/// outcome here: if it fires, a seat was sold twice by some other path, which is a bug. The exception is left to
/// propagate (B2), so it rolls back the payment event and the booking with it and the provider sends the event again.
/// </summary>
internal sealed class IssueTicketsHandler(ITicketRepository tickets) : IEventHandler<BookingPaidIntegrationEvent>
{
    public async Task HandleAsync(BookingPaidIntegrationEvent @event, CancellationToken ct)
    {
        tickets.AddRange(@event.Seats.Select(seat => Ticket.Issue(
            EntityId.New<TicketId>(),
            @event.BookingId,
            @event.CustomerId,
            @event.ShowtimeId,
            seat.ShowtimeSeatId,
            seat.SeatLabel,
            @event.OccurredAt)));

        var saved = await tickets.SaveChangesAsync(ct);
        if (saved.IsFailure)
        {
            throw new InvalidOperationException(
                $"Tickets of booking {@event.BookingId} were not saved: {saved.Error.Code}.");
        }
    }
}
