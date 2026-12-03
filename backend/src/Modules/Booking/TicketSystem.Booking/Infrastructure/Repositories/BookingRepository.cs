using TicketSystem.Booking.Application.Abstractions;
using TicketSystem.Shared.Abstractions.Results;

using BookingAggregate = TicketSystem.Booking.Domain.Bookings.Booking;

namespace TicketSystem.Booking.Infrastructure.Repositories;

/// <summary>EF Core implementation of <see cref="IBookingRepository"/>.</summary>
internal sealed class BookingRepository(BookingDbContext db) : IBookingRepository
{
    public void Add(BookingAggregate booking) => db.Bookings.Add(booking);

    public async Task<Result> SaveChangesAsync(CancellationToken ct)
    {
        // No constraint of these tables is an expected business outcome yet: a violation is a bug and goes up (B2).
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }
}
