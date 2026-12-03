using Microsoft.EntityFrameworkCore;

using Npgsql;

using TicketSystem.Scheduling.Application.Abstractions;
using TicketSystem.Scheduling.Domain.Rooms;
using TicketSystem.Scheduling.Domain.Showtimes;
using TicketSystem.Scheduling.Infrastructure.Configurations;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Scheduling.Infrastructure.Repositories;

/// <summary>EF Core implementation of <see cref="IRoomRepository"/>.</summary>
internal sealed class RoomRepository(SchedulingDbContext db) : IRoomRepository
{
    // Raw SQL because EF Core has no way to ask for a row lock (data-model.md, "Sửa sơ đồ"). FromSql binds the
    // values as parameters; the lock clause is a constant.
    public Task<Room?> GetOwnedForUpdateAsync(RoomId id, Guid ownerId, CancellationToken ct) =>
        db.Rooms
            .FromSql($"SELECT * FROM scheduling.rooms WHERE id = {id.Value} AND owner_id = {ownerId} FOR UPDATE")
            .Include(room => room.Seats)
            .SingleOrDefaultAsync(ct);

    public Task<bool> HasActiveShowtimesAsync(RoomId id, DateTimeOffset now, CancellationToken ct) =>
        db.Showtimes.AnyAsync(
            showtime => showtime.RoomId == id && showtime.Status != ShowtimeStatus.Cancelled && showtime.EndsAt > now,
            ct);

    public void Add(Room room) => db.Rooms.Add(room);

    public async Task<Result> SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return Result.Success();
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: RoomConfiguration.OwnerNameUniqueIndex,
        })
        {
            // Only this one index is an expected business outcome (B2); any other unique violation is a bug and goes up.
            return RoomErrors.NameTaken;
        }
    }
}
