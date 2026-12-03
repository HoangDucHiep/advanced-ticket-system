using System.ComponentModel.DataAnnotations;

using TicketSystem.Scheduling.Domain.Rooms;

namespace TicketSystem.Scheduling.Application.Rooms;

/// <summary>One seat of a room as the caller writes it, in the body and in the commands. Syntax is checked here.</summary>
public sealed record SeatRequest(
    [Required] string RowLabel,
    [Range(1, int.MaxValue)] int SeatNumber,
    [Required] string SeatType)
{
    internal SeatDraft ToDraft() => new(RowLabel, SeatNumber, SeatType);
}
