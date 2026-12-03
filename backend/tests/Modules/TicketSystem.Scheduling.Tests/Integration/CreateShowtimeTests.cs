using System.Net;

using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using TicketSystem.Scheduling.Contracts;
using TicketSystem.Shared.Abstractions.Events;
using TicketSystem.Shared.Abstractions.Persistence;
using TicketSystem.Testing;

namespace TicketSystem.Scheduling.Tests.Integration;

/// <summary>POST /api/manager/showtimes (FR-21, BR-20) and the generation of seats in Inventory (D4 #5, R1).</summary>
public sealed class CreateShowtimeTests(ContainersFixture containers) : SchedulingTestBase(containers)
{
    [Fact]
    public async Task CreateShowtime_overlapping_in_same_room_returns_409()
    {
        await using var api = CreateApi();
        var client = api.CreateClient();
        var manager = NewManager(api);
        var movie = await CreateMovieAsync(api, client, durationMinutes: 120);
        var room = await CreateRoomAsync(client, manager, "Room 1", Seats(("Standard", 4)));
        var otherRoom = await CreateRoomAsync(client, manager, "Room 2", Seats(("Standard", 4)));
        var start = Tomorrow(api);
        var prices = PricesFor("Standard");
        // The first showtime runs from start to start + 120 minutes, so the room is free again at start + 135.
        (await CreateShowtimeAsync(client, manager, movie, room, start, prices)).StatusCode.ShouldBe(HttpStatusCode.Created);

        var inside = await CreateShowtimeAsync(client, manager, movie, room, start.AddMinutes(60), prices);
        var tooClose = await CreateShowtimeAsync(client, manager, movie, room, start.AddMinutes(134), prices);
        var sameTimeOtherRoom = await CreateShowtimeAsync(client, manager, movie, otherRoom, start, prices);
        var exactlyAfterBuffer = await CreateShowtimeAsync(client, manager, movie, room, start.AddMinutes(135), prices);

        inside.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await CodeAsync(inside)).ShouldBe("SHOWTIME_OVERLAP");
        tooClose.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await CodeAsync(tooClose)).ShouldBe("SHOWTIME_OVERLAP");
        sameTimeOtherRoom.StatusCode.ShouldBe(HttpStatusCode.Created);
        exactlyAfterBuffer.StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Fact]
    [Trait("Category", "Concurrency")]
    public async Task CreateShowtime_concurrently_same_slot_one_wins()
    {
        await using var api = CreateApi();
        var client = api.CreateClient();
        var manager = NewManager(api);
        var movie = await CreateMovieAsync(api, client);
        var room = await CreateRoomAsync(client, manager, "Room 1", Seats(("Standard", 4)));
        var prices = PricesFor("Standard");
        // Warm up the host so that the race is not delayed by one-time startup work.
        await CreateShowtimeAsync(client, manager, movie, room, Tomorrow(api).AddDays(30), prices);

        var run = await ConcurrencyRunner.RunWithStatsAsync(parallelism: 10, rounds: 3, async (round, _) =>
            (await CreateShowtimeAsync(client, manager, movie, room, Tomorrow(api).AddDays(round), prices)).StatusCode);

        run.Rounds.ShouldAllBe(round => round.MaxInFlight > 1);
        foreach (var round in run.Results.Chunk(10))
        {
            round.Count(status => status == HttpStatusCode.Created).ShouldBe(1);
            round.Count(status => status == HttpStatusCode.Conflict).ShouldBe(9);
        }

        (await CountAsync("scheduling.showtimes")).ShouldBe(4);
        (await CountAsync("inventory.showtime_seats")).ShouldBe(4 * 4); // seats only for the winners
    }

    [Fact]
    public async Task CreateShowtime_generates_one_seat_per_room_seat()
    {
        await using var api = CreateApi();
        var client = api.CreateClient();
        var manager = NewManager(api);
        var movie = await CreateMovieAsync(api, client);
        var room = await CreateRoomAsync(client, manager, "Room 1", Seats(("Standard", 4), ("VIP", 3), ("Couple", 2)));

        var response = await CreateShowtimeAsync(
            client, manager, movie, room, Tomorrow(api), PricesFor("Standard", "VIP", "Couple"));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var body = await ReadAsync(response);
        body.GetProperty("status").GetString().ShouldBe("NotOnSale");
        body.GetProperty("seatCount").GetInt32().ShouldBe(9);
        var showtime = body.GetProperty("id").GetGuid();

        (await CountAsync("inventory.showtime_seats", "showtime_id = @id", ("id", showtime))).ShouldBe(9);
        (await CountAsync("inventory.showtime_seats", "showtime_id = @id AND status = 'Available' AND version = 0", ("id", showtime)))
            .ShouldBe(9);
        // One showtime seat per room seat: same ids, and row, number and seat type copied from the room seat.
        (await CountAsync(
            "inventory.showtime_seats ss JOIN scheduling.room_seats rs ON rs.id = ss.room_seat_id",
            "ss.showtime_id = @id AND ss.row_label = rs.row_label AND ss.seat_number = rs.seat_number AND ss.seat_type = rs.seat_type",
            ("id", showtime))).ShouldBe(9);
    }

    [Fact]
    public async Task CreateShowtime_failure_leaves_no_seats()
    {
        await using var api = CreateApi();
        var probe = new SeatProbe();
        await using var failing = api.WithWebHostBuilder(host => host.ConfigureTestServices(services =>
        {
            // Registered after the handler of Inventory, so it runs after the seats were written, in the same transaction.
            services.AddSingleton(probe);
            services.AddScoped<IEventHandler<ShowtimeCreatedIntegrationEvent>, FailAfterSeatsHandler>();
        }));
        var client = failing.CreateClient();
        var manager = NewManager(api);
        var movie = await CreateMovieAsync(api, client);
        var room = await CreateRoomAsync(client, manager, "Room 1", Seats(("Standard", 5)));

        var response = await CreateShowtimeAsync(client, manager, movie, room, Tomorrow(api), PricesFor("Standard"));

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        probe.SeatsSeenInsideTransaction.ShouldBe(5); // the seats existed while the transaction was open...
        (await CountAsync("scheduling.showtimes")).ShouldBe(0); // ...and the failure took the showtime and the seats with it
        (await CountAsync("scheduling.ticket_prices")).ShouldBe(0);
        (await CountAsync("inventory.showtime_seats")).ShouldBe(0);
    }

    [Fact]
    public async Task CreateShowtime_missing_price_for_seat_type_returns_422()
    {
        await using var api = CreateApi();
        var client = api.CreateClient();
        var manager = NewManager(api);
        var movie = await CreateMovieAsync(api, client);
        var room = await CreateRoomAsync(client, manager, "Room 1", Seats(("Standard", 4), ("VIP", 2)));

        var response = await CreateShowtimeAsync(client, manager, movie, room, Tomorrow(api), PricesFor("Standard"));

        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await CodeAsync(response)).ShouldBe("MISSING_PRICE");
        (await CountAsync("scheduling.showtimes")).ShouldBe(0);
        (await CountAsync("inventory.showtime_seats")).ShouldBe(0);
    }

    [Theory]
    [InlineData(-1, "NEGATIVE_PRICE")]
    [InlineData(0, null)] // free is allowed (FR-21: only negative prices are refused)
    public async Task CreateShowtime_checks_the_amount_of_a_price(long amount, string? errorCode)
    {
        await using var api = CreateApi();
        var client = api.CreateClient();
        var manager = NewManager(api);
        var movie = await CreateMovieAsync(api, client);
        var room = await CreateRoomAsync(client, manager, "Room 1", Seats(("Standard", 4)));

        var response = await CreateShowtimeAsync(
            client, manager, movie, room, Tomorrow(api), new { seatType = "Standard", amount });

        response.StatusCode.ShouldBe(errorCode is null ? HttpStatusCode.Created : HttpStatusCode.UnprocessableEntity);
        if (errorCode is not null)
        {
            (await CodeAsync(response)).ShouldBe(errorCode);
        }
    }

    [Fact]
    public async Task CreateShowtime_starting_in_the_past_returns_422()
    {
        await using var api = CreateApi();
        var client = api.CreateClient();
        var manager = NewManager(api);
        var movie = await CreateMovieAsync(api, client);
        var room = await CreateRoomAsync(client, manager, "Room 1", Seats(("Standard", 4)));

        var response = await CreateShowtimeAsync(
            client, manager, movie, room, api.Time.GetUtcNow().AddMinutes(-1), PricesFor("Standard"));

        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await CodeAsync(response)).ShouldBe("STARTS_IN_PAST");
    }

    [Fact]
    public async Task CreateShowtime_with_unknown_movie_returns_404()
    {
        await using var api = CreateApi();
        var client = api.CreateClient();
        var manager = NewManager(api);
        var room = await CreateRoomAsync(client, manager, "Room 1", Seats(("Standard", 4)));

        var response = await CreateShowtimeAsync(client, manager, Guid.CreateVersion7(), room, Tomorrow(api), PricesFor("Standard"));

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await CodeAsync(response)).ShouldBe("MOVIE_NOT_FOUND");
    }

    [Fact]
    public async Task CreateShowtime_in_room_of_other_owner_returns_404()
    {
        await using var api = CreateApi();
        var client = api.CreateClient();
        var owner = NewManager(api);
        var movie = await CreateMovieAsync(api, client);
        var room = await CreateRoomAsync(client, owner, "Room 1", Seats(("Standard", 4)));

        var response = await CreateShowtimeAsync(client, NewManager(api), movie, room, Tomorrow(api), PricesFor("Standard"));

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await CodeAsync(response)).ShouldBe("ROOM_NOT_FOUND");
        (await CountAsync("scheduling.showtimes")).ShouldBe(0);
    }

    /// <summary>The handler of a test that fails after Inventory wrote its seats: it counts them, then throws.</summary>
    private sealed class FailAfterSeatsHandler(IUnitOfWork unitOfWork, SeatProbe probe)
        : IEventHandler<ShowtimeCreatedIntegrationEvent>
    {
        public async Task HandleAsync(ShowtimeCreatedIntegrationEvent @event, CancellationToken ct)
        {
            await using var command = unitOfWork.Connection.CreateCommand();
            command.Transaction = unitOfWork.Transaction;
            command.CommandText = "SELECT count(*) FROM inventory.showtime_seats";
            probe.SeatsSeenInsideTransaction = (long)(await command.ExecuteScalarAsync(ct))!;

            throw new InvalidOperationException("Failure after the seats were generated.");
        }
    }

    private sealed class SeatProbe
    {
        public long SeatsSeenInsideTransaction { get; set; }
    }
}
