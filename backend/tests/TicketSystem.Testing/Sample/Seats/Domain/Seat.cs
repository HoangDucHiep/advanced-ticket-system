using TicketSystem.Shared.Abstractions.Domain;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Testing.Sample.Seats.Domain;

/// <summary>Aggregate root of the sample module: a seat that one user can claim, once.</summary>
public sealed class Seat : AggregateRoot<SeatId>
{
    private Seat(SeatId id, SeatLabel label)
        : base(id)
    {
        Label = label;
    }

    /// <summary>Parameterless constructor for EF materialization only.</summary>
    private Seat()
    {
    }

    /// <summary>Gets the label of the seat.</summary>
    public SeatLabel Label { get; private set; } = null!;

    /// <summary>Gets who claimed the seat, or <c>null</c> while it is free.</summary>
    public Guid? ClaimedBy { get; private set; }

    /// <summary>Gets when the seat was claimed, or <c>null</c> while it is free.</summary>
    public DateTimeOffset? ClaimedAt { get; private set; }

    /// <summary>Creates a free seat.</summary>
    public static Seat Create(SeatLabel label) => new(SeatId.From(Guid.CreateVersion7()), label);

    /// <summary>Claims the seat for <paramref name="userId"/>; a seat that is taken refuses with a conflict.</summary>
    public Result Claim(Guid userId, DateTimeOffset now)
    {
        if (ClaimedBy is not null)
        {
            return SeatErrors.AlreadyClaimed;
        }

        ClaimedBy = userId;
        ClaimedAt = now;
        RaiseDomainEvent(new SeatClaimedDomainEvent(Id, Label.Value, userId, now));
        return Result.Success();
    }
}
