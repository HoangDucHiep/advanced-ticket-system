using TicketSystem.Scheduling.Domain.Rooms;
using TicketSystem.Shared.Abstractions.Domain;

namespace TicketSystem.Scheduling.Domain.Showtimes;

/// <summary>The price of one seat type on one showtime, in VND. Identified by its showtime and seat type.</summary>
internal sealed record TicketPrice(SeatType SeatType, long Amount) : ValueObject;
