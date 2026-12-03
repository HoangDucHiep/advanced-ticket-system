using Dapper;

using TicketSystem.Booking.Application.Holds;
using TicketSystem.Booking.Domain.Bookings;
using TicketSystem.Payment.Contracts;
using TicketSystem.Scheduling.Contracts;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Persistence;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Booking.Application.Bookings;

/// <summary>Read side (B8): one booking of the caller with its seats and payment. Owner only; the owner filter is the 404 of someone else's.</summary>
internal sealed class GetBookingHandler(IUnitOfWork unitOfWork, IShowtimeLookup showtimes, IPayments payments)
    : IQueryHandler<GetBookingQuery, BookingResponse>
{
    // Hand-written (C-20): a flat DTO of the booking and its lines in one round trip, no aggregate to rebuild. The
    // customer is in the WHERE, so a booking of someone else returns no row. Lines are ordered by label with the "C"
    // collation, the same ordinal order the hold uses for its response.
    private const string Sql = """
        SELECT id, showtime_id AS ShowtimeId, status, expires_at AS ExpiresAt, total_amount AS TotalAmount,
               created_at AS CreatedAt
        FROM booking.bookings
        WHERE id = @bookingId AND customer_id = @customerId;

        SELECT showtime_seat_id AS SeatId, seat_label AS Label, seat_type AS SeatType, price
        FROM booking.booking_lines
        WHERE booking_id = @bookingId
        ORDER BY seat_label COLLATE "C";
        """;

    public async Task<Result<BookingResponse>> HandleAsync(GetBookingQuery query, CancellationToken ct)
    {
        await unitOfWork.BeginAsync(ct);

        using var result = await unitOfWork.Connection.QueryMultipleAsync(new CommandDefinition(
            Sql,
            new { bookingId = query.BookingId, customerId = query.CustomerId },
            unitOfWork.Transaction,
            cancellationToken: ct));

        var booking = await result.ReadSingleOrDefaultAsync<BookingRow>();
        if (booking is null)
        {
            return BookingErrors.NotFound;
        }

        var lines = (await result.ReadAsync<BookingLineResponse>()).ToList();
        var header = (await showtimes.FindHeadersAsync([booking.ShowtimeId], ct)).Single();

        // Payment answers on the same connection and transaction; null until the customer started paying.
        var payment = await payments.FindByBookingAsync(query.BookingId, ct);

        return new BookingResponse(
            booking.Id,
            new BookingShowtimeResponse(header.ShowtimeId, header.MovieTitle, header.StartsAt),
            booking.Status,
            booking.ExpiresAt,
            booking.CreatedAt,
            lines,
            booking.TotalAmount,
            payment is null ? null : new BookingPaymentStatusResponse(payment.Status, payment.RefundStatus));
    }

    private sealed record BookingRow(
        Guid Id, Guid ShowtimeId, string Status, DateTimeOffset ExpiresAt, long TotalAmount, DateTimeOffset CreatedAt);
}
