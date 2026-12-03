using TicketSystem.Scheduling.Application.Abstractions;
using TicketSystem.Scheduling.Domain.Showtimes;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Events;
using TicketSystem.Shared.Abstractions.Persistence;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Scheduling.Application.Showtimes;

/// <summary>Deletes a showtime and, through the event published before the commit, its seats in Inventory.</summary>
internal sealed class DeleteShowtimeHandler(
    IUnitOfWork unitOfWork, IShowtimeRepository showtimes, IEventPublisher events, TimeProvider time)
    : ICommandHandler<DeleteShowtimeCommand, Guid>
{
    public async Task<Result<Guid>> HandleAsync(DeleteShowtimeCommand command, CancellationToken ct)
    {
        await unitOfWork.BeginAsync(ct);

        var showtime = await showtimes.GetOwnedAsync(ShowtimeId.From(command.ShowtimeId), command.OwnerId, ct);
        if (showtime is null)
        {
            return ShowtimeErrors.NotFound;
        }

        var deleted = showtime.Delete(time.GetUtcNow());
        if (deleted.IsFailure)
        {
            return deleted.Error;
        }

        showtimes.Remove(showtime);
        var saved = await showtimes.SaveChangesAsync(ct);
        if (saved.IsFailure)
        {
            return saved.Error;
        }

        foreach (var domainEvent in showtime.DequeueDomainEvents())
        {
            await events.PublishAsync(domainEvent, ct);
        }

        await unitOfWork.CommitAsync(ct);
        return showtime.Id.Value;
    }
}
