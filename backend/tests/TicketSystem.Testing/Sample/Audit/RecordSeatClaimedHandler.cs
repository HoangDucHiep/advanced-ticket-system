using TicketSystem.Shared.Abstractions.Events;
using TicketSystem.Testing.Sample.Seats.Contracts;

namespace TicketSystem.Testing.Sample.Audit;

/// <summary>
/// The reaction of the second module to the contract of the first one (B13): it runs inside the transaction of the
/// claim, so if it throws, the claim is rolled back too.
/// </summary>
internal sealed class RecordSeatClaimedHandler(AuditDbContext db, AuditFailureSwitch failure)
    : IEventHandler<SeatClaimedIntegrationEvent>
{
    public async Task HandleAsync(SeatClaimedIntegrationEvent @event, CancellationToken cancellationToken)
    {
        db.Entries.Add(new AuditEntry
        {
            Id = @event.EventId,
            Kind = "seat-claimed",
            Subject = @event.SeatLabel,
            RecordedAt = @event.OccurredAt,
        });
        await db.SaveChangesAsync(cancellationToken);

        // Thrown AFTER the write, so a test proves that a row already written is rolled back too.
        if (failure.FailNext)
        {
            throw new InvalidOperationException("audit module failed");
        }
    }
}

/// <summary>Test switch: while set, the audit handler fails after writing its row.</summary>
public sealed class AuditFailureSwitch
{
    private volatile bool _failNext;

    /// <summary>Gets or sets whether the audit handler throws.</summary>
    public bool FailNext
    {
        get => _failNext;
        set => _failNext = value;
    }
}
