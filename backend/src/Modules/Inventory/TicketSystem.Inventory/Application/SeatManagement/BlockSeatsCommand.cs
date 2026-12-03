using TicketSystem.Shared.Abstractions.Application;

namespace TicketSystem.Inventory.Application.SeatManagement;

/// <summary>Blocks the seats, all or none (BR-11). Only the owner of the showtime or an administrator may.</summary>
public sealed record BlockSeatsCommand(Guid CallerId, bool IsAdministrator, Guid ShowtimeId, IReadOnlyList<Guid> SeatIds)
    : ICommand<BlockedSeatsResponse>;
