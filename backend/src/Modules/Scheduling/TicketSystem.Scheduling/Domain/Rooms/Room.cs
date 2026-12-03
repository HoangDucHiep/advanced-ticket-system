using TicketSystem.Shared.Abstractions.Domain;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Scheduling.Domain.Rooms;

/// <summary>
/// Aggregate root: a room of one theater manager and its seat layout. The seat count is not stored;
/// it is the number of seats.
/// </summary>
internal sealed class Room : AggregateRoot<RoomId>
{
    private readonly List<RoomSeat> _seats = [];

    private Room(RoomId id, Guid ownerId, string name, DateTimeOffset now)
        : base(id)
    {
        OwnerId = ownerId;
        Name = name;
        CreatedAt = now;
    }

    /// <summary>Parameterless constructor for EF materialization only.</summary>
    private Room()
    {
    }

    /// <summary>Gets the theater manager who created the room.</summary>
    public Guid OwnerId { get; private set; }

    /// <summary>Gets the name, unique among the rooms of the same owner.</summary>
    public string Name { get; private set; } = null!;

    /// <summary>Gets when the room was created.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gets the seats of the layout.</summary>
    public IReadOnlyList<RoomSeat> Seats => _seats;

    /// <summary>Returns the kinds of seat in the room; a showtime needs a price for every one of them.</summary>
    public IReadOnlySet<SeatType> SeatTypes() => _seats.Select(seat => seat.SeatType).ToHashSet();

    /// <summary>Creates a room with its seats, or says what is wrong with them.</summary>
    public static Result<Room> Create(Guid ownerId, string name, IReadOnlyList<SeatDraft> seats, DateTimeOffset now)
    {
        var room = new Room(EntityId.New<RoomId>(), ownerId, name, now);
        var placed = room.ReplaceSeats(seats);
        return placed.IsFailure ? placed.Error : room;
    }

    /// <summary>
    /// Replaces the whole layout. The caller has already checked that no showtime is active (INV-13); that needs
    /// the database and the lock on the room row.
    /// </summary>
    public Result ReplaceSeats(IReadOnlyList<SeatDraft> drafts)
    {
        var replacement = new List<RoomSeat>(drafts.Count);
        foreach (var draft in drafts)
        {
            if (!SeatTypeParser.TryParse(draft.SeatType, out var seatType))
            {
                return RoomErrors.InvalidSeatType;
            }

            replacement.Add(new RoomSeat(Id, draft.RowLabel, draft.SeatNumber, seatType));
        }

        if (replacement.Select(seat => (seat.RowLabel, seat.SeatNumber)).Distinct().Count() != replacement.Count)
        {
            return RoomErrors.DuplicateSeatPosition;
        }

        _seats.Clear();
        _seats.AddRange(replacement);
        return Result.Success();
    }
}
