using TicketSystem.Shared.Abstractions.Results;
using TicketSystem.Ticketing.Application.Abstractions;
using TicketSystem.Ticketing.Domain.Tickets;

namespace TicketSystem.Ticketing.Infrastructure.Repositories;

/// <summary>EF Core implementation of <see cref="ITicketRepository"/>.</summary>
internal sealed class TicketRepository(TicketingDbContext db) : ITicketRepository
{
    public void AddRange(IEnumerable<Ticket> tickets) => db.Tickets.AddRange(tickets);

    public async Task<Result> SaveChangesAsync(CancellationToken ct)
    {
        // No constraint of this table is an expected business outcome: a violation (UNIQUE showtime_seat_id) is a bug and
        // goes up as an exception, so the whole transaction rolls back (B2).
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }
}
