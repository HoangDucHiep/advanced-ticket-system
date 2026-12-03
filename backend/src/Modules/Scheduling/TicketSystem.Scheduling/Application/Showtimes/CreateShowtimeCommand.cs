using TicketSystem.Shared.Abstractions.Application;

namespace TicketSystem.Scheduling.Application.Showtimes;

/// <summary>Schedules a movie in a room of the owner with a price per seat type. It is not on sale yet.</summary>
public sealed record CreateShowtimeCommand(
    Guid OwnerId,
    Guid MovieId,
    Guid RoomId,
    DateTimeOffset StartsAt,
    DateTimeOffset? EndsAt,
    IReadOnlyList<PriceRequest> Prices) : ICommand<ShowtimeResponse>;
