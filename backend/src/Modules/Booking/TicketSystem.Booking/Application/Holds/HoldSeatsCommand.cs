using TicketSystem.Shared.Abstractions.Application;

namespace TicketSystem.Booking.Application.Holds;

/// <summary>Holds the seats for the customer, all or none (FR-02).</summary>
public sealed record HoldSeatsCommand(Guid CustomerId, Guid ShowtimeId, IReadOnlyList<Guid> SeatIds)
    : ICommand<HoldSeatsResponse>;
