using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using TicketSystem.IdentityAccess.Contracts;
using TicketSystem.Testing;

namespace TicketSystem.Inventory.Tests.Integration;

/// <summary>
/// Base of the integration tests of Inventory: real Postgres, data of the previous test deleted before each test (B18).
/// A showtime is built through the HTTP API of Scheduling, the way a theater manager does it, so the seats exist because
/// the event of R1 generated them; a test then puts single seats into the state it needs with SQL.
/// </summary>
[Collection(ContainersFixture.CollectionName)]
public abstract class InventoryTestBase(ContainersFixture containers) : IAsyncLifetime
{
    protected ContainersFixture Containers { get; } = containers;

    public Task InitializeAsync() => Containers.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    protected ApiFactory CreateApi() => new(Containers) { MigrateOnStartup = true };

    protected sealed record Manager(Guid Id, string Token);

    /// <summary>A host, a client, a manager and one showtime of a room with <c>A1..A4</c> standard and <c>B1..B2</c> VIP seats.</summary>
    protected sealed record Scenario(ApiFactory Api, HttpClient Client, Manager Manager, Guid Showtime) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync() => await Api.DisposeAsync();
    }

    protected static Manager NewManager(ApiFactory api)
    {
        var id = Guid.CreateVersion7();
        return new Manager(id, api.Tokens.For(Roles.TheaterManager, id));
    }

    /// <summary>Builds the room and the showtime; the showtime is on sale when <paramref name="onSale"/> is set.</summary>
    protected async Task<Scenario> ShowtimeAsync(bool onSale = true)
    {
        var api = CreateApi();
        var client = api.CreateClient();
        var manager = NewManager(api);

        var movie = (await ReadAsync(await SendAsync(
            client, HttpMethod.Post, "/api/admin/movies", api.Tokens.For(Roles.Administrator),
            new { title = "A movie", description = (string?)null, durationMinutes = 120 }))).GetProperty("id").GetGuid();

        var room = (await ReadAsync(await SendAsync(
            client, HttpMethod.Post, "/api/manager/rooms", manager.Token,
            new
            {
                name = "Room 1",
                seats = Enumerable.Range(1, 4).Select(n => new { rowLabel = "A", seatNumber = n, seatType = "Standard" })
                    .Concat(Enumerable.Range(1, 2).Select(n => new { rowLabel = "B", seatNumber = n, seatType = "VIP" })),
            }))).GetProperty("id").GetGuid();

        var created = await SendAsync(
            client, HttpMethod.Post, "/api/manager/showtimes", manager.Token,
            new
            {
                movieId = movie,
                roomId = room,
                startsAt = Tomorrow(api),
                prices = new[] { new { seatType = "Standard", amount = 90_000 }, new { seatType = "VIP", amount = 150_000 } },
            });
        created.EnsureSuccessStatusCode();
        var showtime = (await ReadAsync(created)).GetProperty("id").GetGuid();

        if (onSale)
        {
            (await SendAsync(client, HttpMethod.Post, $"/api/manager/showtimes/{showtime}/open-sale", manager.Token))
                .EnsureSuccessStatusCode();
        }

        return new Scenario(api, client, manager, showtime);
    }

    /// <summary>Tomorrow, on the minute, by the clock of the host.</summary>
    protected static DateTimeOffset Tomorrow(ApiFactory api)
    {
        var tomorrow = api.Time.GetUtcNow().AddDays(1);
        return new DateTimeOffset(tomorrow.Ticks - (tomorrow.Ticks % TimeSpan.TicksPerMinute), TimeSpan.Zero);
    }

    protected static async Task<HttpResponseMessage> SendAsync(
        HttpClient client, HttpMethod method, string url, string? token, object? body = null)
    {
        using var request = new HttpRequestMessage(method, url);
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await client.SendAsync(request);
    }

    protected static async Task<JsonElement> ReadAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    protected static async Task<string> CodeAsync(HttpResponseMessage response) =>
        (await ReadAsync(response)).GetProperty("code").GetString()!;

    /// <summary>The id of the seat with this label (<c>A1</c>, <c>B2</c>) of the showtime.</summary>
    protected async Task<Guid> SeatAsync(Guid showtime, string label) =>
        await ScalarAsync<Guid>(
            "SELECT id FROM inventory.showtime_seats WHERE showtime_id = @showtime AND row_label = @row AND seat_number = @number",
            ("showtime", showtime), ("row", label[..1]), ("number", int.Parse(label[1..], System.Globalization.CultureInfo.InvariantCulture)));

    protected async Task<Guid[]> SeatsAsync(Guid showtime, params string[] labels)
    {
        var ids = new List<Guid>();
        foreach (var label in labels)
        {
            ids.Add(await SeatAsync(showtime, label));
        }

        return [.. ids];
    }

    /// <summary>Puts the seat into <c>Held</c> until <paramref name="until"/>, as the hold use case of M1-04 will.</summary>
    protected Task HoldAsync(Guid seat, DateTimeOffset until) =>
        TestSql.ExecuteAsync(
            Containers.PostgresConnectionString,
            "UPDATE inventory.showtime_seats SET status = 'Held', hold_id = @hold, held_until = @until WHERE id = @seat",
            ("hold", Guid.CreateVersion7()), ("until", until), ("seat", seat));

    protected Task SellAsync(Guid seat) => SetStatusAsync(seat, "Sold");

    protected Task SetStatusAsync(Guid seat, string status) =>
        TestSql.ExecuteAsync(
            Containers.PostgresConnectionString,
            "UPDATE inventory.showtime_seats SET status = @status WHERE id = @seat",
            ("status", status), ("seat", seat));

    protected Task<string?> StatusAsync(Guid seat) =>
        ScalarAsync<string>("SELECT status FROM inventory.showtime_seats WHERE id = @seat", ("seat", seat));

    protected async Task<long> VersionAsync(Guid seat) =>
        await ScalarAsync<long>("SELECT version FROM inventory.showtime_seats WHERE id = @seat", ("seat", seat));

    protected Task<T?> ScalarAsync<T>(string sql, params (string Name, object Value)[] parameters) =>
        TestSql.ScalarAsync<T>(Containers.PostgresConnectionString, sql, parameters);
}
