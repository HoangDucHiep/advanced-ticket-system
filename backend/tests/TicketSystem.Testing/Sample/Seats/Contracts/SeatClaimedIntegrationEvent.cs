using TicketSystem.Shared.Abstractions.Events;

namespace TicketSystem.Testing.Sample.Seats.Contracts;

/// <summary>The contract of the Seats module: a seat was claimed. Flat types only (ADR-0019).</summary>
public sealed record SeatClaimedIntegrationEvent(
    Guid EventId, DateTimeOffset OccurredAt, Guid SeatId, string SeatLabel, Guid UserId) : IIntegrationEvent;
