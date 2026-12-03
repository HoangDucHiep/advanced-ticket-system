using System.Net;

using Npgsql;

using TicketSystem.Testing;

namespace TicketSystem.Scheduling.Tests.Integration;

/// <summary>Rooms and their seat layout (FR-20, INV-08, INV-13).</summary>
public sealed class RoomTests(ContainersFixture containers) : SchedulingTestBase(containers)
{
    [Fact]
    public async Task CreateRoom_returns_201_and_stores_the_seats()
    {
        await using var api = CreateApi();
        var client = api.CreateClient();
        var manager = NewManager(api);

        var response = await SendAsync(
            client,
            HttpMethod.Post,
            "/api/manager/rooms",
            manager.Token,
            new { name = "Room 1", seats = Seats(("Standard", 4), ("VIP", 3)) });

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var body = await ReadAsync(response);
        body.GetProperty("name").GetString().ShouldBe("Room 1");
        body.GetProperty("seatCount").GetInt32().ShouldBe(7);
        var id = body.GetProperty("id").GetGuid();
        (await CountAsync("scheduling.room_seats", "room_id = @id", ("id", id))).ShouldBe(7);
        (await ScalarAsync<Guid>("SELECT owner_id FROM scheduling.rooms WHERE id = @id", ("id", id))).ShouldBe(manager.Id);
    }

    [Theory]
    [InlineData("Standard", 1, "DUPLICATE_SEAT_POSITION")]
    [InlineData("Balcony", 1, "INVALID_SEAT_TYPE")]
    [InlineData("vip", 1, "INVALID_SEAT_TYPE")]
    public async Task CreateRoom_with_a_wrong_seat_returns_422(string seatType, int number, string code)
    {
        await using var api = CreateApi();
        var client = api.CreateClient();
        var seats = new[]
        {
            new { rowLabel = "A", seatNumber = 1, seatType = "Standard" },
            new { rowLabel = "A", seatNumber = number, seatType },
        };

        var response = await SendAsync(
            client, HttpMethod.Post, "/api/manager/rooms", NewManager(api).Token, new { name = "Room 1", seats });

        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await CodeAsync(response)).ShouldBe(code);
        (await CountAsync("scheduling.rooms")).ShouldBe(0);
    }

    [Fact]
    public async Task CreateRoom_without_seats_returns_400()
    {
        await using var api = CreateApi();
        var client = api.CreateClient();

        var response = await SendAsync(
            client, HttpMethod.Post, "/api/manager/rooms", NewManager(api).Token, new { name = "Room 1", seats = Array.Empty<object>() });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateRoom_with_a_name_the_owner_already_has_returns_409()
    {
        await using var api = CreateApi();
        var client = api.CreateClient();
        var manager = NewManager(api);
        await CreateRoomAsync(client, manager, "Room 1", Seats(("Standard", 2)));

        var again = await SendAsync(
            client, HttpMethod.Post, "/api/manager/rooms", manager.Token, new { name = "Room 1", seats = Seats(("Standard", 2)) });
        var otherManager = await SendAsync(
            client, HttpMethod.Post, "/api/manager/rooms", NewManager(api).Token, new { name = "Room 1", seats = Seats(("Standard", 2)) });

        again.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await CodeAsync(again)).ShouldBe("ROOM_NAME_TAKEN");
        otherManager.StatusCode.ShouldBe(HttpStatusCode.Created); // the name only has to be free among the rooms of one owner
    }

    [Fact]
    public async Task ListRooms_returns_only_the_rooms_of_the_caller()
    {
        await using var api = CreateApi();
        var client = api.CreateClient();
        var manager = NewManager(api);
        await CreateRoomAsync(client, manager, "B room", Seats(("Standard", 2)));
        await CreateRoomAsync(client, manager, "A room", Seats(("Standard", 3)));
        await CreateRoomAsync(client, NewManager(api), "Someone else", Seats(("Standard", 5)));

        var response = await SendAsync(client, HttpMethod.Get, "/api/manager/rooms", manager.Token);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var rooms = (await ReadAsync(response)).EnumerateArray().ToList();
        rooms.Select(room => room.GetProperty("name").GetString()).ShouldBe(["A room", "B room"]);
        rooms.Select(room => room.GetProperty("seatCount").GetInt32()).ShouldBe([3, 2]);
    }

    [Fact]
    public async Task ReplaceRoomSeats_replaces_the_layout_when_no_showtime_is_active()
    {
        await using var api = CreateApi();
        var client = api.CreateClient();
        var manager = NewManager(api);
        var room = await CreateRoomAsync(client, manager, "Room 1", Seats(("Standard", 4)));

        var response = await SendAsync(
            client,
            HttpMethod.Put,
            $"/api/manager/rooms/{room}/seats",
            manager.Token,
            new { seats = Seats(("Standard", 4), ("VIP", 2)) }); // positions A1..A4 are written again

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadAsync(response)).GetProperty("seatCount").GetInt32().ShouldBe(6);
        (await CountAsync("scheduling.room_seats", "room_id = @id", ("id", room))).ShouldBe(6);
        (await CountAsync("scheduling.room_seats", "room_id = @id AND seat_type = 'VIP'", ("id", room))).ShouldBe(2);
    }

    [Fact]
    public async Task ReplaceRoomSeats_with_active_showtime_returns_409()
    {
        await using var api = CreateApi();
        var client = api.CreateClient();
        var manager = NewManager(api);
        var movie = await CreateMovieAsync(api, client);
        var room = await CreateRoomAsync(client, manager, "Room 1", Seats(("Standard", 4)));
        await CreateShowtimeIdAsync(client, manager, movie, room, Tomorrow(api), PricesFor("Standard"));

        var response = await SendAsync(
            client, HttpMethod.Put, $"/api/manager/rooms/{room}/seats", manager.Token, new { seats = Seats(("Standard", 9)) });

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await CodeAsync(response)).ShouldBe("ROOM_HAS_ACTIVE_SHOWTIMES");
        (await CountAsync("scheduling.room_seats", "room_id = @id", ("id", room))).ShouldBe(4); // unchanged
    }

    [Fact]
    public async Task ReplaceRoomSeats_after_every_showtime_has_ended_returns_200()
    {
        await using var api = CreateApi();
        var client = api.CreateClient();
        var manager = NewManager(api);
        var movie = await CreateMovieAsync(api, client);
        var room = await CreateRoomAsync(client, manager, "Room 1", Seats(("Standard", 4)));
        await CreateShowtimeIdAsync(client, manager, movie, room, Tomorrow(api), PricesFor("Standard"));
        api.Time.Advance(TimeSpan.FromDays(2)); // the showtime has ended

        var response = await SendAsync(
            client, HttpMethod.Put, $"/api/manager/rooms/{room}/seats", manager.Token, new { seats = Seats(("Standard", 9)) });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await CountAsync("scheduling.room_seats", "room_id = @id", ("id", room))).ShouldBe(9);
    }

    [Fact]
    public async Task ReplaceRoomSeats_of_other_owner_returns_404()
    {
        await using var api = CreateApi();
        var client = api.CreateClient();
        var room = await CreateRoomAsync(client, NewManager(api), "Room 1", Seats(("Standard", 4)));

        var response = await SendAsync(
            client, HttpMethod.Put, $"/api/manager/rooms/{room}/seats", NewManager(api).Token, new { seats = Seats(("Standard", 9)) });

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await CodeAsync(response)).ShouldBe("ROOM_NOT_FOUND");
        (await CountAsync("scheduling.room_seats", "room_id = @id", ("id", room))).ShouldBe(4);
    }

    /// <summary>
    /// The lock of INV-13, shown deterministically. A showtime insert that is not committed yet holds a share lock on the
    /// room row (the foreign key), which a plain check for active showtimes cannot see. The change of layout has to
    /// wait for it, and then see the showtime.
    /// </summary>
    [Fact]
    [Trait("Category", "Concurrency")]
    public async Task ReplaceRoomSeats_waits_for_a_showtime_that_is_being_created()
    {
        await using var api = CreateApi();
        var client = api.CreateClient();
        var manager = NewManager(api);
        var movie = await CreateMovieAsync(api, client);
        var room = await CreateRoomAsync(client, manager, "Room 1", Seats(("Standard", 4)));
        var start = Tomorrow(api);

        await using var creating = new NpgsqlConnection(Containers.PostgresConnectionString);
        await creating.OpenAsync();
        await using var transaction = await creating.BeginTransactionAsync();
        await using (var insert = new NpgsqlCommand(
            "INSERT INTO scheduling.showtimes (id, movie_id, room_id, owner_id, starts_at, ends_at, status, created_at) "
            + "VALUES (@id, @movie, @room, @owner, @start, @end, 'NotOnSale', now())",
            creating,
            transaction))
        {
            insert.Parameters.AddWithValue("id", Guid.CreateVersion7());
            insert.Parameters.AddWithValue("movie", movie);
            insert.Parameters.AddWithValue("room", room);
            insert.Parameters.AddWithValue("owner", manager.Id);
            insert.Parameters.AddWithValue("start", start);
            insert.Parameters.AddWithValue("end", start.AddHours(2));
            await insert.ExecuteNonQueryAsync();
        }

        var replace = SendAsync(
            client, HttpMethod.Put, $"/api/manager/rooms/{room}/seats", manager.Token, new { seats = Seats(("Standard", 9)) });
        var finishedEarly = await Task.WhenAny(replace, Task.Delay(TimeSpan.FromSeconds(1))) == replace;
        await transaction.CommitAsync();

        finishedEarly.ShouldBeFalse("the change of layout must wait for the uncommitted showtime");
        var response = await replace;
        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await CodeAsync(response)).ShouldBe("ROOM_HAS_ACTIVE_SHOWTIMES");
        (await CountAsync("scheduling.room_seats", "room_id = @id", ("id", room))).ShouldBe(4);
    }
}
