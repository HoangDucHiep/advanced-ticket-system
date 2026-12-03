using Dapper;

using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Persistence;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Scheduling.Application.Movies;

/// <summary>Read side (B8): Dapper straight into the DTO, no aggregate and no cache (that arrives in M3-03).</summary>
internal sealed class ListMoviesHandler(IUnitOfWork unitOfWork, TimeProvider time)
    : IQueryHandler<ListMoviesQuery, PagedResponse<MovieSummaryResponse>>
{
    // Hand-written (C-20): a GROUP BY with min() and paging that goes straight into the DTO. EF would need a GroupBy
    // it translates poorly, and the public list is read far more often than anything is written. The WHERE matches the
    // partial index (status, starts_at) WHERE status = 'OnSale'. The second statement counts the movies for the pager.
    private const string Sql = """
        SELECT m.id, m.title, m.duration_minutes AS DurationMinutes, min(s.starts_at) AS NextShowtimeAt
        FROM scheduling.showtimes s
        JOIN scheduling.movies m ON m.id = s.movie_id
        WHERE s.status = 'OnSale' AND s.starts_at > @now
        GROUP BY m.id, m.title, m.duration_minutes
        ORDER BY min(s.starts_at), m.title, m.id
        LIMIT @pageSize OFFSET @offset;

        SELECT count(DISTINCT movie_id)::int
        FROM scheduling.showtimes
        WHERE status = 'OnSale' AND starts_at > @now;
        """;

    public async Task<Result<PagedResponse<MovieSummaryResponse>>> HandleAsync(ListMoviesQuery query, CancellationToken ct)
    {
        await unitOfWork.BeginAsync(ct);

        using var result = await unitOfWork.Connection.QueryMultipleAsync(new CommandDefinition(
            Sql,
            new { now = time.GetUtcNow(), pageSize = query.PageSize, offset = (query.Page - 1) * query.PageSize },
            unitOfWork.Transaction,
            cancellationToken: ct));

        var movies = (await result.ReadAsync<MovieSummaryResponse>()).ToList();
        var total = await result.ReadSingleAsync<int>();
        return new PagedResponse<MovieSummaryResponse>(movies, query.Page, query.PageSize, total);
    }
}
