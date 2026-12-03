using TicketSystem.Shared.Abstractions.Results;

using BookingAggregate = TicketSystem.Booking.Domain.Bookings.Booking;

namespace TicketSystem.Booking.Application.Abstractions;

/// <summary>Saves the <see cref="BookingAggregate"/> aggregate (B8). Reads of bookings are query handlers, not this port.</summary>
internal interface IBookingRepository
{
    /// <summary>Tracks a new booking with its lines and history; nothing is written until <see cref="SaveChangesAsync"/>.</summary>
    void Add(BookingAggregate booking);

    /// <summary>Writes the tracked changes. The caller commits afterwards.</summary>
    Task<Result> SaveChangesAsync(CancellationToken ct);
}
