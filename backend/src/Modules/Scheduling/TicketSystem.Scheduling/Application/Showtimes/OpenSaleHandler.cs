using TicketSystem.Scheduling.Application.Abstractions;
using TicketSystem.Scheduling.Domain.Showtimes;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Persistence;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Scheduling.Application.Showtimes;

/// <summary>Moves a showtime from <c>NotOnSale</c> to <c>OnSale</c>. It only changes the state; its seats already exist.</summary>
internal sealed class OpenSaleHandler(IUnitOfWork unitOfWork, IShowtimeRepository showtimes, TimeProvider time)
    : ICommandHandler<OpenSaleCommand, ShowtimeStatusResponse>
{
    public async Task<Result<ShowtimeStatusResponse>> HandleAsync(OpenSaleCommand command, CancellationToken ct)
    {
        await unitOfWork.BeginAsync(ct);

        var showtime = await showtimes.GetOwnedAsync(ShowtimeId.From(command.ShowtimeId), command.OwnerId, ct);
        if (showtime is null)
        {
            return ShowtimeErrors.NotFound;
        }

        var opened = showtime.OpenSale(time.GetUtcNow());
        if (opened.IsFailure)
        {
            return opened.Error;
        }

        var saved = await showtimes.SaveChangesAsync(ct);
        if (saved.IsFailure)
        {
            return saved.Error;
        }

        await unitOfWork.CommitAsync(ct);
        return new ShowtimeStatusResponse(showtime.Id.Value, showtime.Status.ToString());
    }
}
