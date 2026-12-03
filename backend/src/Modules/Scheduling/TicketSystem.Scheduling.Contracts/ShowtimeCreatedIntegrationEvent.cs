using TicketSystem.Shared.Abstractions.Events;

namespace TicketSystem.Scheduling.Contracts;

/// <summary>
/// A showtime was created. Carries the seats of its room, so the receiver needs nothing else from
/// Scheduling. It is delivered inside the transaction that creates the showtime.
/// </summary>
public sealed record ShowtimeCreatedIntegrationEvent(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid ShowtimeId,
    IReadOnlyList<RoomSeatDto> Seats) : IIntegrationEvent;

/// <summary>A seat of the room of a showtime: where it is and what kind it is. Flat on purpose.</summary>
public sealed record RoomSeatDto(Guid RoomSeatId, string RowLabel, int SeatNumber, string SeatType);
