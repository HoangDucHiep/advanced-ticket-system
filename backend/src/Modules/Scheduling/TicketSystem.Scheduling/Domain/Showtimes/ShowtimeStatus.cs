namespace TicketSystem.Scheduling.Domain.Showtimes;

/// <summary>The states of a <see cref="Showtime"/>; stored as text under these names.</summary>
internal enum ShowtimeStatus
{
    NotOnSale,
    OnSale,
    Cancelled,
}
