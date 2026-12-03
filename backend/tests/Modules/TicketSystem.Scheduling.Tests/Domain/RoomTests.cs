using TicketSystem.Scheduling.Domain.Movies;
using TicketSystem.Scheduling.Domain.Rooms;

namespace TicketSystem.Scheduling.Tests.Domain;

/// <summary>The seat layout rules of <see cref="Room"/> (INV-08, INV-10) and the guard of <see cref="Movie"/>. No database.</summary>
public sealed class RoomTests
{
    private static readonly DateTimeOffset Now = new(2030, 1, 1, 10, 0, 0, TimeSpan.Zero);

    private static Room NewRoom() => Room.Create(
        Guid.CreateVersion7(), "Room 1", [new("A", 1, "Standard"), new("B", 1, "VIP")], Now).Value;

    [Fact]
    public void Create_keeps_the_seats_with_their_position_and_type()
    {
        var room = NewRoom();

        room.Seats.Select(seat => (seat.RowLabel, seat.SeatNumber, seat.SeatType))
            .ShouldBe([("A", 1, SeatType.Standard), ("B", 1, SeatType.VIP)]);
        room.Seats.ShouldAllBe(seat => seat.RoomId == room.Id);
        room.SeatTypes().ShouldBe([SeatType.Standard, SeatType.VIP], ignoreOrder: true);
    }

    [Fact]
    public void Create_with_two_seats_at_one_position_fails()
    {
        var result = Room.Create(Guid.CreateVersion7(), "Room 1", [new("A", 1, "Standard"), new("A", 1, "VIP")], Now);

        result.Error.Code.ShouldBe("DUPLICATE_SEAT_POSITION");
    }

    [Theory]
    [InlineData("Balcony")]
    [InlineData("vip")] // names are case sensitive: the value is stored as written
    [InlineData("1")] // a number is not a name
    [InlineData("")]
    public void Create_with_an_unknown_seat_type_fails(string seatType)
    {
        var result = Room.Create(Guid.CreateVersion7(), "Room 1", [new("A", 1, seatType)], Now);

        result.Error.Code.ShouldBe("INVALID_SEAT_TYPE");
    }

    [Fact]
    public void ReplaceSeats_replaces_the_whole_layout()
    {
        var room = NewRoom();

        room.ReplaceSeats([new("C", 5, "Couple")]).IsSuccess.ShouldBeTrue();

        room.Seats.ShouldHaveSingleItem().SeatType.ShouldBe(SeatType.Couple);
        room.SeatTypes().ShouldBe([SeatType.Couple]);
    }

    [Fact]
    public void A_failed_replace_keeps_the_old_layout()
    {
        var room = NewRoom();

        var result = room.ReplaceSeats([new("C", 1, "Couple"), new("C", 1, "Couple")]);

        result.Error.Code.ShouldBe("DUPLICATE_SEAT_POSITION");
        room.Seats.Count.ShouldBe(2);
        room.SeatTypes().ShouldBe([SeatType.Standard, SeatType.VIP], ignoreOrder: true);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void A_movie_with_a_duration_that_is_not_positive_is_refused(int minutes) =>
        Should.Throw<ArgumentOutOfRangeException>(() => Movie.Create("Heat", null, minutes, Now));
}
