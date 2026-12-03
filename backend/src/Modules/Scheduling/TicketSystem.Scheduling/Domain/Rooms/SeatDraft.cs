namespace TicketSystem.Scheduling.Domain.Rooms;

/// <summary>A seat as the caller wrote it, before the room has checked it. The type is still text.</summary>
internal sealed record SeatDraft(string RowLabel, int SeatNumber, string SeatType);
