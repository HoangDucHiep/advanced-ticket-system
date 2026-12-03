using System.ComponentModel.DataAnnotations;

namespace TicketSystem.Booking.Application.Holds;

/// <summary>Settings of a hold (B11). Bound from <c>Booking</c>; the default is 15 minutes (BR-01).</summary>
internal sealed class HoldOptions
{
    public const string SectionName = "Booking";

    /// <summary>Gets how long the seats of a booking stay held.</summary>
    [Range(typeof(TimeSpan), "00:01:00", "24:00:00")]
    public TimeSpan HoldDuration { get; init; } = TimeSpan.FromMinutes(15);
}
