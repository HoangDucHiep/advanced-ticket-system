using Dapper;

using TicketSystem.Scheduling.Contracts;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Persistence;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Booking.Application.Bookings;

/// <summary>
/// Read side (B8): the bookings of the caller, newest first. The movie and the start come from Scheduling through
/// <see cref="IShowtimeLookup"/>, so this handler never reads the <c>scheduling</c> schema.
/// </summary>
internal sealed class GetMyBookingsHandler(IUnitOfWork unitOfWork, IShowtimeLookup showtimes)
    : IQueryHandler<GetMyBookingsQuery, PagedResponse<BookingSummaryResponse>>
{
    // Hand-written (C-20): a flat DTO with a seat count, no aggregate to load and no change tracking. The index
    // (customer_id, created_at DESC) serves the filter and the order; id breaks ties so pages never overlap.
    private const string Sql = """
        SELECT b.id,
               b.showtime_id AS ShowtimeId,
               b.status,
               b.expires_at AS ExpiresAt,
               b.total_amount AS TotalAmount,
               (SELECT count(*)::int FROM booking.booking_lines l WHERE l.booking_id = b.id) AS SeatCount
        FROM booking.bookings b
        WHERE b.customer_id = @customerId
        ORDER BY b.created_at DESC, b.id DESC
        LIMIT @pageSize OFFSET @offset;

        SELECT count(*)::int
        FROM booking.bookings
        WHERE customer_id = @customerId;
        """;

    public async Task<Result<PagedResponse<BookingSummaryResponse>>> HandleAsync(
        GetMyBookingsQuery query, CancellationToken ct)
    {
        await unitOfWork.BeginAsync(ct);

        using var result = await unitOfWork.Connection.QueryMultipleAsync(new CommandDefinition(
            Sql,
            new { customerId = query.CustomerId, pageSize = query.PageSize, offset = (query.Page - 1) * query.PageSize },
            unitOfWork.Transaction,
            cancellationToken: ct));

        var rows = (await result.ReadAsync<BookingRow>()).ToList();
        var total = await result.ReadSingleAsync<int>();

        // An empty page needs no round trip to Scheduling.
        var headers = rows.Count == 0
            ? new Dictionary<Guid, ShowtimeHeader>()
            : (await showtimes.FindHeadersAsync([.. rows.Select(row => row.ShowtimeId).Distinct()], ct))
                .ToDictionary(header => header.ShowtimeId);

        var items = rows
            .Select(row =>
            {
                var header = headers[row.ShowtimeId];
                return new BookingSummaryResponse(
                    row.Id,
                    new BookingShowtimeResponse(header.ShowtimeId, header.MovieTitle, header.StartsAt),
                    row.Status,
                    row.ExpiresAt,
                    row.TotalAmount,
                    row.SeatCount);
            })
            .ToList();

        return new PagedResponse<BookingSummaryResponse>(items, query.Page, query.PageSize, total);
    }

    private sealed record BookingRow(
        Guid Id, Guid ShowtimeId, string Status, DateTimeOffset ExpiresAt, long TotalAmount, int SeatCount);
}
