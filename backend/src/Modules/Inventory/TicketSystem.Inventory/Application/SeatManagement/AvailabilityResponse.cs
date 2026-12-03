namespace TicketSystem.Inventory.Application.SeatManagement;

/// <summary>The four counts of R2; they add up to <paramref name="RoomSeatCount"/> (FR-23).</summary>
public sealed record AvailabilityResponse(int RoomSeatCount, int Available, int Held, int Sold, int Blocked);
