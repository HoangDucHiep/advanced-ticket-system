using TicketSystem.Shared.Abstractions.Domain;

namespace TicketSystem.Testing.Sample.Seats.Domain;

/// <summary>Raised by <see cref="Seat"/> when a user claims it. Stays inside the Seats module (ADR-0019).</summary>
internal sealed record SeatClaimedDomainEvent(SeatId SeatId, string Label, Guid UserId, DateTimeOffset OccurredAt)
    : IDomainEvent;
