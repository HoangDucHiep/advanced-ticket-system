using Microsoft.EntityFrameworkCore;

using Npgsql;

using TicketSystem.Scheduling.Application.Abstractions;
using TicketSystem.Scheduling.Domain.Showtimes;
using TicketSystem.Scheduling.Infrastructure.Configurations;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Scheduling.Infrastructure.Repositories;

/// <summary>EF Core implementation of <see cref="IShowtimeRepository"/>.</summary>
internal sealed class ShowtimeRepository(SchedulingDbContext db) : IShowtimeRepository
{
    public Task<Showtime?> GetOwnedAsync(ShowtimeId id, Guid ownerId, CancellationToken ct)
    {
        return db.Showtimes.SingleOrDefaultAsync(showtime => showtime.Id == id && showtime.OwnerId == ownerId, ct);
    }

    public void Add(Showtime showtime) => db.Showtimes.Add(showtime);

    public void Remove(Showtime showtime) => db.Showtimes.Remove(showtime);

    public async Task<Result> SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return Result.Success();
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.ExclusionViolation,
            ConstraintName: ShowtimeConfiguration.RoomNoOverlapConstraint,
        })
        {
            // Only this constraint is an expected business outcome: two showtimes of one room too close in time.
            return ShowtimeErrors.Overlap;
        }
    }
}
