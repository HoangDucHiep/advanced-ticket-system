using TicketSystem.Inventory.Application.Abstractions;
using TicketSystem.Inventory.Domain.ShowtimeSeats;
using TicketSystem.Scheduling.Contracts;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Persistence;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Inventory.Application.SeatManagement;

/// <summary>
/// <c>Blocked</c> to <c>Available</c> for a list of seats, all or none. Same shape as <see cref="BlockSeatsHandler"/>.
/// </summary>
internal sealed class UnblockSeatsHandler(IUnitOfWork unitOfWork, ISeatBlockSql seatSql, IShowtimeLookup showtimes)
    : ICommandHandler<UnblockSeatsCommand, UnblockedSeatsResponse>
{
    public async Task<Result<UnblockedSeatsResponse>> HandleAsync(UnblockSeatsCommand command, CancellationToken ct)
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

        var unblocked = await seatSql.UnblockAsync(command.ShowtimeId, command.SeatIds, ct);
        if (unblocked.Count != command.SeatIds.Count)
        {
            return ShowtimeSeatErrors.SeatsNotUnblockable([.. command.SeatIds.Except(unblocked)]);
        }

        await unitOfWork.CommitAsync(ct);
        return new UnblockedSeatsResponse(command.SeatIds);
    }
}
