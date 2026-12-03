using TicketSystem.Shared.Abstractions.Application;

namespace TicketSystem.Inventory.Application.SeatMap;

/// <summary>Reads the seat map of a showtime for any viewer.</summary>
public sealed record GetSeatMapQuery(Guid ShowtimeId) : IQuery<SeatMapResponse>;
