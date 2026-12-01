using Microsoft.EntityFrameworkCore;

using TicketSystem.Shared.Abstractions.Results;
using TicketSystem.Testing.Sample.Seats.Application;
using TicketSystem.Testing.Sample.Seats.Domain;

namespace TicketSystem.Testing.Sample.Seats.Infrastructure;

/// <summary>
/// The correct mechanism: the seat row is read with <c>FOR UPDATE</c>, so a second claim of the same seat waits
/// until the first transaction ends, then sees the seat already claimed and gets a conflict.
/// </summary>
internal sealed class SeatRepository(SeatsDbContext db, SeatClaimGap gap) : ISeatRepository
{
    public async Task<Seat?> GetForClaimAsync(SeatLabel label, CancellationToken cancellationToken)
    {
        var seat = await db.Seats
            .FromSql($"SELECT * FROM sample_seats.seats WHERE label = {label.Value} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken);

        await gap.WaitAsync(cancellationToken);
        return seat;
    }

    public async Task<Result> SaveChangesAsync(CancellationToken cancellationToken)
    {
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
