namespace TicketSystem.Booking.Domain.Bookings;

/// <summary>A seat the customer wants, as the server knows it: label and type from Inventory, price from Scheduling.</summary>
internal sealed record SeatToHold(Guid SeatId, string Label, string SeatType, long Price);
