namespace TicketSystem.Scheduling.Application.Movies;

/// <summary>A movie and its showtimes on sale that have not started (FR-12).</summary>
public sealed record MovieShowtimesResponse(MovieResponse Movie, IReadOnlyList<MovieShowtimeResponse> Showtimes);

/// <summary>A showtime on sale as the public sees it: when, where and what each seat type costs.</summary>
public sealed record MovieShowtimeResponse(
    Guid Id,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string RoomName,
    IReadOnlyList<PriceResponse> Prices);

/// <summary>The price of one seat type, in dong.</summary>
public sealed record PriceResponse(string SeatType, long Amount);
