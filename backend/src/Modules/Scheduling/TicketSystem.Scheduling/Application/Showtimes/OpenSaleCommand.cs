using TicketSystem.Shared.Abstractions.Application;

namespace TicketSystem.Scheduling.Application.Showtimes;

/// <summary>Puts a showtime of the owner on sale.</summary>
public sealed record OpenSaleCommand(Guid OwnerId, Guid ShowtimeId) : ICommand<ShowtimeStatusResponse>;
