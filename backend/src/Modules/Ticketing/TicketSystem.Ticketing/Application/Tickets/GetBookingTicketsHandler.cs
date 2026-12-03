using Dapper;

using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Persistence;
using TicketSystem.Shared.Abstractions.Results;
using TicketSystem.Ticketing.Domain.Tickets;

namespace TicketSystem.Ticketing.Application.Tickets;

/// <summary>
/// Read side (B8): the tickets of one booking of the caller. The owner filter is the 404 of someone else's booking, and
/// a booking without tickets (not paid) is as missing as an unknown one.
/// </summary>
internal sealed class GetBookingTicketsHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetBookingTicketsQuery, TicketsResponse>
{
    // Hand-written (C-20): a flat projection, no aggregate to rebuild. customer_id is in the WHERE, so tickets of someone
    // else return no row. The index (booking_id) serves the filter. Ordered by label with the "C" collation, the same
    // ordinal order the booking uses for its lines.
    private const string Sql = """
        SELECT id AS TicketId, booking_id AS BookingId, showtime_id AS ShowtimeId, showtime_seat_id AS ShowtimeSeatId,
               seat_label AS SeatLabel, issued_at AS IssuedAt
        FROM ticketing.tickets
        WHERE booking_id = @bookingId AND customer_id = @customerId
        ORDER BY seat_label COLLATE "C"
        """;

    public async Task<Result<TicketsResponse>> HandleAsync(GetBookingTicketsQuery query, CancellationToken ct)
    {
        await unitOfWork.BeginAsync(ct);

        var tickets = (await unitOfWork.Connection.QueryAsync<TicketResponse>(new CommandDefinition(
            Sql,
            new { bookingId = query.BookingId, customerId = query.CustomerId },
            unitOfWork.Transaction,
            cancellationToken: ct))).ToList();

        return tickets.Count == 0 ? TicketErrors.BookingNotFound : new TicketsResponse(tickets);
    }
}
