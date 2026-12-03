using TicketSystem.Shared.Abstractions.Domain;

namespace TicketSystem.Scheduling.Domain.Rooms;

/// <summary>
/// A physical seat of a <see cref="Room"/>. It has no price and no state; the seat of a showtime,
/// with a state, lives in Inventory.
/// </summary>
internal sealed class RoomSeat : Entity<RoomSeatId>
{
    /// <summary>Gets the room the seat belongs to.</summary>
    public RoomId RoomId { get; private set; }

    /// <summary>Gets the row, for example <c>A</c>.</summary>
    public string RowLabel { get; private set; } = null!;

    /// <summary>Gets the number in the row, from 1.</summary>
    public int SeatNumber { get; private set; }

    /// <summary>Gets the kind of seat.</summary>
    public SeatType SeatType { get; private set; }

    /// <summary>
    /// For EF Core only.
    /// </summary>
    private RoomSeat()
    { }

    internal RoomSeat(RoomId roomId, string rowLabel, int seatNumber, SeatType seatType)
        : base(EntityId.New<RoomSeatId>())
    {
        RoomId = roomId;
        RowLabel = rowLabel;
        SeatNumber = seatNumber;
        SeatType = seatType;
    }
}
