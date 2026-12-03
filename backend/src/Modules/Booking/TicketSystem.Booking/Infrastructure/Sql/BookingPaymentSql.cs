using Dapper;

using TicketSystem.Booking.Application.Abstractions;
using TicketSystem.Shared.Abstractions.Persistence;

namespace TicketSystem.Booking.Infrastructure.Sql;

/// <summary>Hand-written SQL of paying a booking, on the connection and transaction of the unit of work (D7, B8).</summary>
internal sealed class BookingPaymentSql(IUnitOfWork unitOfWork) : IBookingPaymentSql
{
    // Hand-written (C-20): a flat DTO, the owner filter is the 404 of someone else's booking. "Elapsed" is computed by
    // the database against now(), the same clock that decides the -> Paid step, so the endpoint and the webhook agree on
    // what "expired" means. A booking still AwaitingPayment past its time is as unpayable as an Expired one: the expiry
    // worker may not have run yet (ADR-0015).
    private const string FindForPayment = """
        SELECT status, total_amount AS TotalAmount, expires_at <= now() AS Elapsed
        FROM booking.bookings
        WHERE id = @bookingId AND customer_id = @customerId
        """;

    // Hand-written (C-20, data-model "Câu SQL tay" #3, concurrency.md #7 step 3): the source state AND the time are in
    // the statement, so the row count (0 or 1) decides the branch and two events that both say "paid" cannot both win.
    // The row lock it takes is the first of the lock order after the event row (bookings, then seats, then intents).
    // closed_at is set because CHECK ck_bookings_closed_at_matches_status ties it to leaving AwaitingPayment.
    private const string MarkPaid = """
        UPDATE booking.bookings
        SET status = 'Paid', closed_at = now()
        WHERE id = @bookingId AND status = 'AwaitingPayment' AND expires_at > now()
        RETURNING customer_id AS CustomerId, showtime_id AS ShowtimeId
        """;

    // Hand-written (C-20): booking_history is append-only, so the entry is a plain INSERT; the aggregate is never loaded
    // on this path, which is why EF does not write it.
    private const string AddHistory = """
        INSERT INTO booking.booking_history (booking_id, from_status, to_status, reason, occurred_at)
        VALUES (@bookingId, 'AwaitingPayment', 'Paid', 'PaymentSucceeded', now())
        """;

    // Hand-written (C-20): the lines of the event, flat, in the ordinal order the booking uses everywhere.
    private const string Lines = """
        SELECT showtime_seat_id AS ShowtimeSeatId, seat_label AS SeatLabel
        FROM booking.booking_lines
        WHERE booking_id = @bookingId
        ORDER BY seat_label COLLATE "C"
        """;

    /// <inheritdoc />
    public Task<BookingForPayment?> FindForPaymentAsync(Guid bookingId, Guid customerId, CancellationToken ct) =>
        unitOfWork.Connection.QuerySingleOrDefaultAsync<BookingForPayment>(new CommandDefinition(
            FindForPayment, new { bookingId, customerId }, unitOfWork.Transaction, cancellationToken: ct));

    /// <inheritdoc />
    public Task<PaidBooking?> MarkPaidAsync(Guid bookingId, CancellationToken ct) =>
        unitOfWork.Connection.QuerySingleOrDefaultAsync<PaidBooking>(new CommandDefinition(
            MarkPaid, new { bookingId }, unitOfWork.Transaction, cancellationToken: ct));

    /// <inheritdoc />
    public Task AddPaidHistoryAsync(Guid bookingId, CancellationToken ct) =>
        unitOfWork.Connection.ExecuteAsync(new CommandDefinition(
            AddHistory, new { bookingId }, unitOfWork.Transaction, cancellationToken: ct));

    /// <inheritdoc />
    public async Task<IReadOnlyList<PaidLine>> GetLinesAsync(Guid bookingId, CancellationToken ct) =>
        (await unitOfWork.Connection.QueryAsync<PaidLine>(new CommandDefinition(
            Lines, new { bookingId }, unitOfWork.Transaction, cancellationToken: ct))).ToList();
}
