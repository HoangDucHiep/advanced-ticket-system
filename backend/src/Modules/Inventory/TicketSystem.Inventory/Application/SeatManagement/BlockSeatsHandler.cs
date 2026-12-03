using TicketSystem.Inventory.Application.Abstractions;
using TicketSystem.Inventory.Domain.ShowtimeSeats;
using TicketSystem.Scheduling.Contracts;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Persistence;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Inventory.Application.SeatManagement;

/// <summary>
/// <c>Available</c> to <c>Blocked</c> for a list of seats, all or none (BR-11, INV-05). The statement changes only the
/// seats that are still available; when it changed fewer than asked, the handler does not commit, so the transaction
/// rolls back and not even one seat is blocked.
/// </summary>
internal sealed class BlockSeatsHandler(IUnitOfWork unitOfWork, ISeatBlockSql seatSql, IShowtimeLookup showtimes, TimeProvider time)
    : ICommandHandler<BlockSeatsCommand, BlockedSeatsResponse>
{
    public async Task<Result<BlockedSeatsResponse>> HandleAsync(BlockSeatsCommand command, CancellationToken ct)
    {
        var duplicates = SeatIdChecks.Duplicates(command.SeatIds);
        if (duplicates.Count > 0)
        {
            return ShowtimeSeatErrors.InvalidSeats(duplicates);
        }

        await unitOfWork.BeginAsync(ct);

        var access = await ShowtimeAccess.FindManageableAsync(
            showtimes, command.ShowtimeId, command.CallerId, command.IsAdministrator, ct);
        if (access.IsFailure)
        {
            return access.Error;
        }

        if (access.Value.Status == ShowtimeStatusDto.Cancelled)
        {
            return ShowtimeSeatErrors.ShowtimeCancelled;
        }

        var existing = await seatSql.FindSeatsOfShowtimeAsync(command.ShowtimeId, command.SeatIds, ct);
        if (existing.Count != command.SeatIds.Count)
        {
            return ShowtimeSeatErrors.InvalidSeats([.. command.SeatIds.Except(existing)]);
        }

        var blocked = await seatSql.BlockAsync(command.ShowtimeId, command.SeatIds, time.GetUtcNow(), ct);
        if (blocked.Count != command.SeatIds.Count)
        {
            return ShowtimeSeatErrors.SeatsNotBlockable([.. command.SeatIds.Except(blocked)]);
        }

        await unitOfWork.CommitAsync(ct);
        return new BlockedSeatsResponse(command.SeatIds);
    }
}
