namespace TicketSystem.Inventory.Domain.ShowtimeSeats;

/// <summary>The four mutually exclusive states of a <see cref="ShowtimeSeat"/> (state-machines.md); stored as text.</summary>
internal enum SeatStatus
{
    Available,
    Held,
    Sold,
    Blocked,
}
