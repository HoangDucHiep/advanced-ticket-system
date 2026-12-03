using Dapper;

using TicketSystem.Scheduling.Contracts;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Persistence;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Inventory.Application.SeatManagement;

/// <summary>Read side (B8, R2): the four counts of a showtime, computed by Inventory and served to its owner.</summary>
internal sealed class GetAvailabilityHandler(IUnitOfWork unitOfWork, IShowtimeLookup showtimes, TimeProvider time)
    : IQueryHandler<GetAvailabilityQuery, AvailabilityResponse>
{
    // Hand-written (C-20): one aggregate over the seats of the showtime, one row back; EF would load every seat to
    // count them. The room seat count is the number of seats generated for the showtime (one per room seat, R1), so
    // the four counts add up to it by construction: every row falls in exactly one FILTER. A Held seat whose time
    // has passed counts as available (ADR-0015).
    private const string Sql = """
        SELECT count(*)::int AS RoomSeatCount,
               (count(*) FILTER (WHERE status = 'Available' OR (status = 'Held' AND held_until <= @now)))::int AS Available,
               (count(*) FILTER (WHERE status = 'Held' AND held_until > @now))::int AS Held,
               (count(*) FILTER (WHERE status = 'Sold'))::int AS Sold,
               (count(*) FILTER (WHERE status = 'Blocked'))::int AS Blocked
        FROM inventory.showtime_seats
        WHERE showtime_id = @showtimeId
        """;

    public async Task<Result<AvailabilityResponse>> HandleAsync(GetAvailabilityQuery query, CancellationToken ct)
    {
        await unitOfWork.BeginAsync(ct);

        var access = await ShowtimeAccess.FindManageableAsync(
            showtimes, query.ShowtimeId, query.CallerId, query.IsAdministrator, ct);
        if (access.IsFailure)
        {
            return access.Error;
        }

        return await unitOfWork.Connection.QuerySingleAsync<AvailabilityResponse>(new CommandDefinition(
            Sql, new { showtimeId = query.ShowtimeId, now = time.GetUtcNow() }, unitOfWork.Transaction, cancellationToken: ct));
    }
}
