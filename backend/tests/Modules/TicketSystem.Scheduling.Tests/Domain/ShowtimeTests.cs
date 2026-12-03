using TicketSystem.Scheduling.Domain.Movies;
using TicketSystem.Scheduling.Domain.Rooms;
using TicketSystem.Scheduling.Domain.Showtimes;

namespace TicketSystem.Scheduling.Tests.Domain;

/// <summary>The state rules and the price rules of <see cref="Showtime"/> (state-machines.md, INV-01). No database.</summary>
public sealed class ShowtimeTests
{
    private static readonly DateTimeOffset Now = new(2030, 1, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Start = Now.AddDays(1);

    private static readonly Movie Movie = Movie.Create("Heat", null, durationMinutes: 120, Now);

    private static readonly Room Room = Room.Create(
        Guid.CreateVersion7(),
        "Room 1",
        [new("A", 1, "Standard"), new("A", 2, "Standard"), new("B", 1, "VIP")],
        Now).Value;

    private static PriceDraft[] AllPrices => [new("Standard", 90_000), new("VIP", 150_000)];

    private static Showtime NewShowtime() => Showtime.Create(Movie, Room, Start, null, AllPrices, Now).Value;

    [Fact]
    public void Create_starts_not_on_sale_ends_after_the_running_time_and_belongs_to_the_owner_of_the_room()
    {
        var showtime = NewShowtime();

        showtime.Status.ShouldBe(ShowtimeStatus.NotOnSale);
        showtime.StartsAt.ShouldBe(Start);
        showtime.EndsAt.ShouldBe(Start.AddMinutes(120));
        showtime.OwnerId.ShouldBe(Room.OwnerId);
        showtime.MovieId.ShouldBe(Movie.Id);
        showtime.RoomId.ShouldBe(Room.Id);
        showtime.Prices.ShouldBe([new TicketPrice(SeatType.Standard, 90_000), new TicketPrice(SeatType.VIP, 150_000)]);
    }

    [Fact]
    public void Create_raises_one_showtime_created_event_for_the_room()
    {
        var showtime = NewShowtime();

        var raised = showtime.DequeueDomainEvents().ShouldHaveSingleItem().ShouldBeOfType<ShowtimeCreatedDomainEvent>();
        raised.ShowtimeId.ShouldBe(showtime.Id);
        raised.RoomId.ShouldBe(Room.Id);
        raised.OccurredAt.ShouldBe(Now);
        showtime.DequeueDomainEvents().ShouldBeEmpty(); // dequeued once
    }

    [Fact]
    public void Create_uses_the_end_when_one_is_given()
    {
        var end = Start.AddMinutes(45);

        Showtime.Create(Movie, Room, Start, end, AllPrices, Now).Value.EndsAt.ShouldBe(end);
    }

    [Theory]
    [InlineData("Standard", "MISSING_PRICE")] // the room has VIP seats too
    [InlineData("VIP", "MISSING_PRICE")]
    public void Create_without_a_price_for_every_seat_type_of_the_room_fails(string onlyType, string code)
    {
        var result = Showtime.Create(Movie, Room, Start, null, [new(onlyType, 1)], Now);

        result.Error.Code.ShouldBe(code);
    }

    [Fact]
    public void Create_with_a_price_for_a_seat_type_that_the_room_does_not_have_is_allowed()
    {
        var result = Showtime.Create(Movie, Room, Start, null, [.. AllPrices, new PriceDraft("Couple", 1)], Now);

        result.IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public void Create_with_a_negative_price_fails()
    {
        var result = Showtime.Create(Movie, Room, Start, null, [new("Standard", -1), new("VIP", 1)], Now);

        result.Error.Code.ShouldBe("NEGATIVE_PRICE");
    }

    [Fact]
    public void Create_with_two_prices_for_one_seat_type_fails()
    {
        var result = Showtime.Create(Movie, Room, Start, null, [.. AllPrices, new PriceDraft("VIP", 1)], Now);

        result.Error.Code.ShouldBe("DUPLICATE_PRICE");
    }

    [Fact]
    public void Create_with_an_unknown_seat_type_in_a_price_fails()
    {
        var result = Showtime.Create(Movie, Room, Start, null, [.. AllPrices, new PriceDraft("Balcony", 1)], Now);

        result.Error.Code.ShouldBe("INVALID_SEAT_TYPE");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-60)]
    public void Create_that_starts_now_or_earlier_fails(int minutesFromNow)
    {
        var result = Showtime.Create(Movie, Room, Now.AddMinutes(minutesFromNow), null, AllPrices, Now);

        result.Error.Code.ShouldBe("STARTS_IN_PAST");
    }

    [Fact]
    public void Create_that_ends_before_it_starts_fails()
    {
        var result = Showtime.Create(Movie, Room, Start, Start, AllPrices, Now);

        result.Error.Code.ShouldBe("ENDS_BEFORE_START");
    }

    [Fact]
    public void OpenSale_moves_a_showtime_that_is_not_on_sale_to_on_sale()
    {
        var showtime = NewShowtime();

        showtime.OpenSale(Now).IsSuccess.ShouldBeTrue();

        showtime.Status.ShouldBe(ShowtimeStatus.OnSale);
    }

    [Fact]
    public void OpenSale_twice_fails_because_the_showtime_is_not_editable_any_more()
    {
        var showtime = NewShowtime();
        showtime.OpenSale(Now);

        showtime.OpenSale(Now).Error.Code.ShouldBe("SHOWTIME_NOT_EDITABLE");
    }

    [Fact]
    public void OpenSale_at_or_after_the_start_fails()
    {
        var showtime = NewShowtime();

        showtime.OpenSale(Start).Error.Code.ShouldBe("SHOWTIME_STARTED");
        showtime.Status.ShouldBe(ShowtimeStatus.NotOnSale);
    }

    [Fact]
    public void Reschedule_while_not_on_sale_replaces_the_time_and_the_prices()
    {
        var showtime = NewShowtime();
        var newStart = Start.AddHours(3);

        var result = showtime.Reschedule(Movie, Room, newStart, null, [new("Standard", 1), new("VIP", 2)], Now);

        result.IsSuccess.ShouldBeTrue();
        showtime.StartsAt.ShouldBe(newStart);
        showtime.EndsAt.ShouldBe(newStart.AddMinutes(120));
        showtime.Prices.ShouldBe([new TicketPrice(SeatType.Standard, 1), new TicketPrice(SeatType.VIP, 2)]);
    }

    [Fact]
    public void Reschedule_after_open_sale_fails_and_changes_nothing()
    {
        var showtime = NewShowtime();
        showtime.OpenSale(Now);

        var result = showtime.Reschedule(Movie, Room, Start.AddHours(3), null, AllPrices, Now);

        result.Error.Code.ShouldBe("SHOWTIME_NOT_EDITABLE");
        showtime.StartsAt.ShouldBe(Start);
    }

    [Fact]
    public void A_failed_reschedule_keeps_the_old_time_and_prices()
    {
        var showtime = NewShowtime();

        var result = showtime.Reschedule(Movie, Room, Start.AddHours(3), null, [new("Standard", 1)], Now);

        result.Error.Code.ShouldBe("MISSING_PRICE");
        showtime.StartsAt.ShouldBe(Start);
        showtime.Prices.ShouldBe([new TicketPrice(SeatType.Standard, 90_000), new TicketPrice(SeatType.VIP, 150_000)]);
    }

    [Fact]
    public void Delete_while_not_on_sale_raises_a_showtime_deleted_event()
    {
        var showtime = NewShowtime();
        showtime.DequeueDomainEvents(); // forget the created event

        showtime.Delete(Now).IsSuccess.ShouldBeTrue();

        showtime.DequeueDomainEvents().ShouldHaveSingleItem().ShouldBeOfType<ShowtimeDeletedDomainEvent>()
            .ShowtimeId.ShouldBe(showtime.Id);
    }

    [Fact]
    public void Delete_after_open_sale_fails_and_raises_nothing()
    {
        var showtime = NewShowtime();
        showtime.OpenSale(Now);
        showtime.DequeueDomainEvents();

        showtime.Delete(Now).Error.Code.ShouldBe("SHOWTIME_NOT_EDITABLE");

        showtime.DequeueDomainEvents().ShouldBeEmpty();
    }
}
