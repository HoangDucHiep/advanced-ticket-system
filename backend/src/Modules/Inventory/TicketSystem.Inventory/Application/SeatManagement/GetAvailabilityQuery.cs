using TicketSystem.Shared.Abstractions.Application;

namespace TicketSystem.Inventory.Application.SeatManagement;

/// <summary>Reads the four counts of a showtime for its owner, or for an administrator.</summary>
public sealed record GetAvailabilityQuery(Guid CallerId, bool IsAdministrator, Guid ShowtimeId)
    : IQuery<AvailabilityResponse>;
