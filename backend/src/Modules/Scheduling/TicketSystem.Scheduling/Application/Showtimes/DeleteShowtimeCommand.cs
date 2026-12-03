using TicketSystem.Shared.Abstractions.Application;

namespace TicketSystem.Scheduling.Application.Showtimes;

/// <summary>Deletes a showtime of the owner that is not on sale, with the seats generated for it. Returns its id.</summary>
public sealed record DeleteShowtimeCommand(Guid OwnerId, Guid ShowtimeId) : ICommand<Guid>;
