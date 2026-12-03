namespace TicketSystem.Scheduling.Domain.Rooms;

/// <summary>The kind of a seat; the price of a showtime is set per kind. Stored as text under these names.
/// </summary>
internal enum SeatType
{
    Standard,
    Couple,
    VIP,
}

/// <summary>Reads a <see cref="SeatType"/> from text.</summary>
internal static class SeatTypeParser
{
    /// <summary>Accepts exactly one of the enum names; a number, another casing or an unknown word fails.</summary>
    public static bool TryParse(string? text, out SeatType seatType)
    {
        return Enum.TryParse(text, ignoreCase: false, out seatType) && seatType.ToString() == text;
    }
}
