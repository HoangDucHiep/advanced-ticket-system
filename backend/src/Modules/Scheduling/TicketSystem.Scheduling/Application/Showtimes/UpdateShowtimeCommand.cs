using TicketSystem.Shared.Abstractions.Application;

namespace TicketSystem.Scheduling.Application.Showtimes;

/// <summary>Changes the time and the prices of a showtime of the owner that is not on sale.</summary>
public sealed record UpdateShowtimeCommand(
    Guid OwnerId,
    Guid ShowtimeId,
    DateTimeOffset StartsAt,
    DateTimeOffset? EndsAt,
    IReadOnlyList<PriceRequest> Prices) : ICommand<ShowtimeResponse>;
