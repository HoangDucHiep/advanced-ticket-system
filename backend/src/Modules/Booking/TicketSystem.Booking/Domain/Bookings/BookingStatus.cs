namespace TicketSystem.Booking.Domain.Bookings;

/// <summary>The states of a <see cref="Booking"/> (state-machines.md); stored as text under these names.</summary>
internal enum BookingStatus
{
    AwaitingPayment,
    Paid,
    Expired,
    Cancelled,
}

/// <summary>Why a booking was cancelled (INV-06); stored as text under these names.</summary>
internal enum BookingCancelReason
{
    Customer,
    ShowtimeCancelled,
}
