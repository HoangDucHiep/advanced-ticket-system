using TicketSystem.Shared.Abstractions.Domain;

namespace TicketSystem.Booking.Domain.Bookings;

/// <summary>Typed id of a <see cref="Booking"/>; it is also the <c>hold_id</c> on the seats the booking holds.</summary>
internal readonly record struct BookingId(Guid Value) : IEntityId<BookingId>
{
    /// <inheritdoc />
    public static BookingId From(Guid value) => new(value);
}
