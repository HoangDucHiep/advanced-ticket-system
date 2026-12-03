namespace TicketSystem.Scheduling.Application.Rooms;

/// <summary>A room as the API shows it, with the number of its seats.</summary>
public sealed record RoomResponse(Guid Id, string Name, int SeatCount);
