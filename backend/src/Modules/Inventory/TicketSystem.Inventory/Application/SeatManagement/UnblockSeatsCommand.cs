using TicketSystem.Shared.Abstractions.Application;

namespace TicketSystem.Inventory.Application.SeatManagement;

/// <summary>Makes blocked seats available again, all or none. Only the owner of the showtime or an administrator may.</summary>
public sealed record UnblockSeatsCommand(Guid CallerId, bool IsAdministrator, Guid ShowtimeId, IReadOnlyList<Guid> SeatIds)
    : ICommand<UnblockedSeatsResponse>;
