namespace TicketSystem.Ticketing.Application.Tickets;

/// <summary>The tickets of one booking, ordered by seat label.</summary>
public sealed record TicketsResponse(IReadOnlyList<TicketResponse> Items);

/// <summary>One ticket. The QR code comes with M2-09.</summary>
public sealed record TicketResponse(
    Guid TicketId,
    Guid BookingId,
    Guid ShowtimeId,
    Guid ShowtimeSeatId,
    string SeatLabel,
    DateTimeOffset IssuedAt);
