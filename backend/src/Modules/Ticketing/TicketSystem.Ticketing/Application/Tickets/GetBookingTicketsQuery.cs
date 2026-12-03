using TicketSystem.Shared.Abstractions.Application;

namespace TicketSystem.Ticketing.Application.Tickets;

/// <summary>Reads the tickets of one booking of the caller (FR-17).</summary>
public sealed record GetBookingTicketsQuery(Guid CustomerId, Guid BookingId) : IQuery<TicketsResponse>;
