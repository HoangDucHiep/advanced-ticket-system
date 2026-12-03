using System.ComponentModel.DataAnnotations;

using TicketSystem.Scheduling.Domain.Showtimes;

namespace TicketSystem.Scheduling.Application.Showtimes;

/// <summary>The price of one seat type of a showtime as the caller writes it. The amount is in VND.</summary>
public sealed record PriceRequest([Required] string SeatType, long Amount)
{
    internal PriceDraft ToDraft() => new(SeatType, Amount);
}
