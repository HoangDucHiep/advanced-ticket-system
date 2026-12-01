using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Events;
using TicketSystem.Shared.Abstractions.Persistence;
using TicketSystem.Shared.Abstractions.Results;
using TicketSystem.Testing.Sample.Seats.Domain;

namespace TicketSystem.Testing.Sample.Seats.Application;

/// <summary>
/// The sample use case, shaped like every real one (B6, B7, B13): begin, load, run the aggregate, save, publish
/// the events of the aggregate BEFORE commit, commit. Returning early without commit rolls everything back.
/// </summary>
internal sealed class ClaimSeatHandler(
    IUnitOfWork unitOfWork, ISeatRepository seats, IEventPublisher events, TimeProvider time)
    : ICommandHandler<ClaimSeatCommand, SeatClaimResponse>
{
    public async Task<Result<SeatClaimResponse>> HandleAsync(
        ClaimSeatCommand command, CancellationToken cancellationToken)
    {
        var label = SeatLabel.Create(command.SeatLabel);
        if (label.IsFailure)
        {
            return label.Error;
        }

        await unitOfWork.BeginAsync(cancellationToken);

        var seat = await seats.GetForClaimAsync(label.Value, cancellationToken);
        if (seat is null)
        {
            return SeatErrors.NotFound;
        }

        var claimed = seat.Claim(command.UserId, time.GetUtcNow());
        if (claimed.IsFailure)
        {
            return claimed.Error;
        }

        var saved = await seats.SaveChangesAsync(cancellationToken);
        if (saved.IsFailure)
        {
            return saved.Error;
        }

        foreach (var domainEvent in seat.DequeueDomainEvents())
        {
            await events.PublishAsync(domainEvent, cancellationToken);
        }

        await unitOfWork.CommitAsync(cancellationToken);
        return new SeatClaimResponse(seat.Id.Value, seat.Label.Value, command.UserId, seat.ClaimedAt!.Value);
    }
}
