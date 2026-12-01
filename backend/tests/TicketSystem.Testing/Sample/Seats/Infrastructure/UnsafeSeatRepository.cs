using Microsoft.EntityFrameworkCore;

using TicketSystem.Shared.Abstractions.Results;
using TicketSystem.Testing.Sample.Seats.Application;
using TicketSystem.Testing.Sample.Seats.Domain;

namespace TicketSystem.Testing.Sample.Seats.Infrastructure;

/// <summary>
/// The WRONG mechanism, the negative control for <see cref="SeatRepository"/>: a plain read with no lock, then a
/// write. Two overlapping claims both read a free seat and both succeed. Registered only by the test assembly,
/// under <see cref="UnsafeVariants.SeatReadThenWrite"/>.
/// </summary>
internal sealed class UnsafeSeatRepository(SeatsDbContext db, SeatClaimGap gap) : ISeatRepository
{
    public async Task<Seat?> GetForClaimAsync(SeatLabel label, CancellationToken cancellationToken)
    {
        var seat = await db.Seats.SingleOrDefaultAsync(s => s.Label == label, cancellationToken);

        await gap.WaitAsync(cancellationToken);
        return seat;
    }

    public async Task<Result> SaveChangesAsync(CancellationToken cancellationToken)
    {
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
