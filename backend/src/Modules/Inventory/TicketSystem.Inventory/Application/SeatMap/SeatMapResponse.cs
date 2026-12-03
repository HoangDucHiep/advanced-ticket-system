namespace TicketSystem.Inventory.Application.SeatMap;

/// <summary>The seat map of a showtime on sale (FR-13): a snapshot, not a promise (BR-23).</summary>
public sealed record SeatMapResponse(
    Guid ShowtimeId,
    DateTimeOffset StartsAt,
    int AvailableSeatCount,
    IReadOnlyList<SeatResponse> Seats,
    DateTimeOffset AsOf);

/// <summary>A seat on the map. <c>Status</c> is <c>Available</c>, <c>Held</c> or <c>Sold</c>; there is no hold time.</summary>
public sealed record SeatResponse(Guid Id, string Row, int Number, string Label, string SeatType, long Price, string Status);
