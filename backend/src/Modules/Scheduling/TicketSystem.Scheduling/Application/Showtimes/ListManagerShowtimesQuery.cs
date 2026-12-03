using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Scheduling.Application.Showtimes;

/// <summary>
/// Lists the showtimes of one owner, by start time. <paramref name="From"/> is inclusive and <paramref name="To"/>
/// exclusive, both on the start of the showtime; <paramref name="Status"/> is a <c>ShowtimeStatus</c> name or <c>null</c>.
/// </summary>
public sealed record ListManagerShowtimesQuery(
    Guid OwnerId,
    DateTimeOffset? From,
    DateTimeOffset? To,
    string? Status,
    int Page,
    int PageSize) : IQuery<PagedResponse<ManagerShowtimeResponse>>;
