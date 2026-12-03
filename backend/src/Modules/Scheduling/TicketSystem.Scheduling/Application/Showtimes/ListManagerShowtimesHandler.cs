using Dapper;

using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Persistence;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Scheduling.Application.Showtimes;

/// <summary>Read side (B8): the showtimes of the caller with their movie and room, filtered and paged.</summary>
internal sealed class ListManagerShowtimesHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<ListManagerShowtimesQuery, PagedResponse<ManagerShowtimeResponse>>
{
    // Hand-written (C-20): optional filters and a join to two tables into a flat DTO; EF would add a Where per filter
    // and a Include per table for a list that only reads. Every parameter is cast because Npgsql sends a null
    // without a type, and "@x IS NULL" alone would not let Postgres infer one. The owner prefix of the index
    // (owner_id, starts_at) serves the filter and the order.
    private const string Sql = """
        SELECT s.id, s.movie_id AS MovieId, m.title AS MovieTitle, s.room_id AS RoomId, r.name AS RoomName,
               s.starts_at AS StartsAt, s.ends_at AS EndsAt, s.status
        FROM scheduling.showtimes s
        JOIN scheduling.movies m ON m.id = s.movie_id
        JOIN scheduling.rooms r ON r.id = s.room_id
        WHERE s.owner_id = @ownerId
          AND (@from::timestamptz IS NULL OR s.starts_at >= @from::timestamptz)
          AND (@to::timestamptz IS NULL OR s.starts_at < @to::timestamptz)
          AND (@status::text IS NULL OR s.status = @status::text)
        ORDER BY s.starts_at, s.id
        LIMIT @pageSize OFFSET @offset;

        SELECT count(*)::int
        FROM scheduling.showtimes s
        WHERE s.owner_id = @ownerId
          AND (@from::timestamptz IS NULL OR s.starts_at >= @from::timestamptz)
          AND (@to::timestamptz IS NULL OR s.starts_at < @to::timestamptz)
          AND (@status::text IS NULL OR s.status = @status::text);
        """;

    public async Task<Result<PagedResponse<ManagerShowtimeResponse>>> HandleAsync(
        ListManagerShowtimesQuery query, CancellationToken ct)
    {
        await unitOfWork.BeginAsync(ct);

        using var result = await unitOfWork.Connection.QueryMultipleAsync(new CommandDefinition(
            Sql,
            new
            {
                ownerId = query.OwnerId,
                from = query.From,
                to = query.To,
                status = query.Status,
                pageSize = query.PageSize,
                offset = (query.Page - 1) * query.PageSize,
            },
            unitOfWork.Transaction,
            cancellationToken: ct));

        var showtimes = (await result.ReadAsync<ManagerShowtimeResponse>()).ToList();
        var total = await result.ReadSingleAsync<int>();
        return new PagedResponse<ManagerShowtimeResponse>(showtimes, query.Page, query.PageSize, total);
    }
}
