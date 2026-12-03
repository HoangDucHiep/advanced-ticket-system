using TicketSystem.Shared.Abstractions.Results;
using TicketSystem.Ticketing.Domain.Tickets;

namespace TicketSystem.Ticketing.Application.Abstractions;

/// <summary>Saves the <see cref="Ticket"/> aggregate (B8). Reads of tickets are query handlers, not this port.</summary>
internal interface ITicketRepository
{
    /// <summary>Tracks new tickets; nothing is written until <see cref="SaveChangesAsync"/>.</summary>
    void AddRange(IEnumerable<Ticket> tickets);

    /// <summary>Writes the tracked changes. The caller of the use case commits afterwards.</summary>
    Task<Result> SaveChangesAsync(CancellationToken ct);
}
