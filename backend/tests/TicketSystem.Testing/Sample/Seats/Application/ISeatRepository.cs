using TicketSystem.Shared.Abstractions.Results;
using TicketSystem.Testing.Sample.Seats.Domain;

namespace TicketSystem.Testing.Sample.Seats.Application;

/// <summary>Loads and saves the <see cref="Seat"/> aggregate (B8). Its implementation is where concurrency is decided.</summary>
internal interface ISeatRepository
{
    /// <summary>Loads the seat to claim it, or <c>null</c> when no seat has that label.</summary>
    Task<Seat?> GetForClaimAsync(SeatLabel label, CancellationToken cancellationToken);

    /// <summary>Saves the aggregate; the caller commits afterwards.</summary>
    Task<Result> SaveChangesAsync(CancellationToken cancellationToken);
}
