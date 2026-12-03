namespace TicketSystem.Booking.Domain.Bookings;

/// <summary>The one place of the seat counting rule (BR-07): a couple seat counts as two, any other seat as one.</summary>
internal static class SeatWeight
{
    /// <summary>The most a booking may weigh (INV-03).</summary>
    public const int MaxPerBooking = 6;

    /// <summary>Returns the weight of a seat of this type.</summary>
    public static short Of(string seatType) => seatType == "Couple" ? (short)2 : (short)1;
}
