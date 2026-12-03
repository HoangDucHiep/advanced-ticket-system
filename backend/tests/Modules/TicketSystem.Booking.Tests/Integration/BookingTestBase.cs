using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using TicketSystem.IdentityAccess.Contracts;
using TicketSystem.Testing;

namespace TicketSystem.Booking.Tests.Integration;

/// <summary>
/// Base of the integration tests of Booking: real Postgres, data of the previous test deleted before each test (B18).
/// A showtime is built through the HTTP API of Scheduling with a manager token, so its seats exist because the event
/// of R1 generated them; bookings are made through the HTTP API of Booking with <c>Customer</c> tokens (C-29), and
/// every state assertion reads the database with SQL instead of trusting a response.
/// </summary>
[Collection(ContainersFixture.CollectionName)]
public abstract class BookingTestBase(ContainersFixture containers) : IAsyncLifetime
{
    protected const string Standard = "Standard";
    protected const string Vip = "VIP";
    protected const string Couple = "Couple";

    protected ContainersFixture Containers { get; } = containers;

    public Task InitializeAsync() => Containers.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    protected ApiFactory CreateApi() => CreateApi(null);

    /// <summary>A host that runs the migrations; <paramref name="configure"/> (optional) puts services over the real ones.</summary>
    protected ApiFactory CreateApi(Action<Microsoft.Extensions.DependencyInjection.IServiceCollection>? configure, string? unsafeVariant = null)
    {
        // The test Postgres allows 100 clients; 100 overlapping requests would each open one and the server would
        // refuse the surplus ("too many clients"). Cap the host's pool so waiting requests queue on the pool instead.
        var api = new ApiFactory(Containers)
        {
            MigrateOnStartup = true,
            UnsafeVariant = unsafeVariant,
            Settings = new Dictionary<string, string>
            {
                ["ConnectionStrings:Postgres"] = Containers.PostgresConnectionString + ";Maximum Pool Size=50",
            },
        };
        if (configure is not null)
        {
            api.WithServices(configure);
        }

        return api;
    }

    /// <summary>A row of seats: label letter, how many seats, and their type.</summary>
    public sealed record Row(string Label, int Count, string SeatType);

    public static readonly Row[] DefaultRows =
    [
        new("A", 6, Standard),
        new("B", 2, Vip),
        new("C", 4, Couple),
    ];

    public sealed record Scenario(ApiFactory Api, HttpClient Client, string ManagerToken, Guid Movie, Guid Room, Guid Showtime)
        : IAsyncDisposable
    {
        public async ValueTask DisposeAsync() => await Api.DisposeAsync();
    }

    /// <summary>
    /// Builds the room (default: <c>A1..A6</c> Standard 90 000, <c>B1..B2</c> VIP 150 000, <c>C1..C4</c> Couple 200 000) and
    /// one showtime tomorrow; on sale unless <paramref name="onSale"/> is false.
    /// </summary>
    protected async Task<Scenario> ShowtimeAsync(
        bool onSale = true, Row[]? rows = null, Action<Microsoft.Extensions.DependencyInjection.IServiceCollection>? configure = null, string? unsafeVariant = null)
    {
        var api = CreateApi(configure, unsafeVariant);
        var client = api.CreateClient();
        var managerId = Guid.CreateVersion7();
        var manager = api.Tokens.For(Roles.TheaterManager, managerId);

        var movie = (await ReadAsync(await SendAsync(
            client, HttpMethod.Post, "/api/admin/movies", api.Tokens.For(Roles.Administrator),
            new { title = "A movie", description = (string?)null, durationMinutes = 120 }))).GetProperty("id").GetGuid();

        var seats = (rows ?? DefaultRows).SelectMany(row => Enumerable.Range(1, row.Count)
            .Select(n => new { rowLabel = row.Label, seatNumber = n, seatType = row.SeatType })).ToArray();
        var room = (await ReadAsync(await SendAsync(
            client, HttpMethod.Post, "/api/manager/rooms", manager, new { name = "Room 1", seats }))).GetProperty("id").GetGuid();

        var scenario = new Scenario(api, client, manager, movie, room, Guid.Empty);
        var showtime = await AddShowtimeAsync(scenario, 1, onSale);
        return scenario with { Showtime = showtime };
    }

    /// <summary>Adds another showtime of the same room, <paramref name="daysAhead"/> days from now; returns its id.</summary>
    protected static async Task<Guid> AddShowtimeAsync(Scenario scenario, int daysAhead, bool onSale = true)
    {
        var start = scenario.Api.Time.GetUtcNow().AddDays(daysAhead);
        start = new DateTimeOffset(start.Ticks - (start.Ticks % TimeSpan.TicksPerMinute), TimeSpan.Zero);
        var created = await SendAsync(
            scenario.Client, HttpMethod.Post, "/api/manager/showtimes", scenario.ManagerToken,
            new
            {
                movieId = scenario.Movie,
                roomId = scenario.Room,
                startsAt = start,
                prices = new[]
                {
                    new { seatType = Standard, amount = 90_000 },
                    new { seatType = Vip, amount = 150_000 },
                    new { seatType = Couple, amount = 200_000 },
                },
            });
        created.EnsureSuccessStatusCode();
        var showtime = (await ReadAsync(created)).GetProperty("id").GetGuid();

        if (onSale)
        {
            (await SendAsync(scenario.Client, HttpMethod.Post, $"/api/manager/showtimes/{showtime}/open-sale", scenario.ManagerToken))
                .EnsureSuccessStatusCode();
        }

        return showtime;
    }

    protected sealed record Customer(Guid Id, string Token);

    protected static Customer NewCustomer(ApiFactory api)
    {
        var id = Guid.CreateVersion7();
        return new Customer(id, api.Tokens.For(Roles.Customer, id));
    }

    protected static string HoldUrl(Guid showtime) => $"/api/showtimes/{showtime}/bookings";

    /// <summary>POSTs a hold the way a customer does; the idempotency key is fresh unless given (<c>null</c> sends none).</summary>
    protected static async Task<HttpResponseMessage> HoldSeatsAsync(
        HttpClient client, Customer customer, Guid showtime, IEnumerable<Guid> seatIds, string? key = "auto")
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, HoldUrl(showtime));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customer.Token);
        if (key is not null)
        {
            request.Headers.Add("Idempotency-Key", key == "auto" ? Guid.NewGuid().ToString("N") : key);
        }

        request.Content = JsonContent.Create(new { seatIds });
        return await client.SendAsync(request);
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
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.Clone();

    protected static async Task<string> CodeAsync(HttpResponseMessage response) =>
        (await ReadAsync(response)).GetProperty("code").GetString()!;

    protected async Task<Guid> SeatAsync(Guid showtime, string label) =>
        await ScalarAsync<Guid>(
            "SELECT id FROM inventory.showtime_seats WHERE showtime_id = @showtime AND row_label = @row AND seat_number = @number",
            ("showtime", showtime), ("row", label[..1]), ("number", int.Parse(label[1..], CultureInfo.InvariantCulture)));

    protected async Task<Guid[]> SeatsAsync(Guid showtime, params string[] labels)
    {
        var ids = new List<Guid>();
        foreach (var label in labels)
        {
            ids.Add(await SeatAsync(showtime, label));
        }

        return [.. ids];
    }

    protected Task<string?> StatusAsync(Guid seat) =>
        ScalarAsync<string>("SELECT status FROM inventory.showtime_seats WHERE id = @seat", ("seat", seat));

    protected Task<Guid?> HoldIdAsync(Guid seat) =>
        ScalarAsync<Guid?>("SELECT hold_id FROM inventory.showtime_seats WHERE id = @seat", ("seat", seat));

    protected Task<T?> ScalarAsync<T>(string sql, params (string Name, object Value)[] parameters) =>
        TestSql.ScalarAsync<T>(Containers.PostgresConnectionString, sql, parameters);

    protected Task<int> ExecuteAsync(string sql, params (string Name, object Value)[] parameters) =>
        TestSql.ExecuteAsync(Containers.PostgresConnectionString, sql, parameters);

    protected Task<long> BookingCountAsync(Guid customer) =>
        ScalarAsync<long>("SELECT count(*) FROM booking.bookings WHERE customer_id = @customer", ("customer", customer));

    protected async Task<long> SeatsNotAvailableAsync(Guid showtime) =>
        await ScalarAsync<long>(
            "SELECT count(*) FROM inventory.showtime_seats WHERE showtime_id = @showtime AND status <> 'Available'",
            ("showtime", showtime));

    /// <summary>Runs the scenario of the all-or-nothing test: X holds C, then Y asks for A, B, C, D in one request.</summary>
    protected async Task<(HttpResponseMessage Response, Guid[] Seats, Guid Y)> TakenSeatScenarioAsync(Scenario scenario)
    {
        var (api, client, _, _, _, showtime) = scenario;
        var seats = await SeatsAsync(showtime, "A1", "A2", "A3", "A4"); // A, B, C, D of the ticket
        var x = NewCustomer(api);
        var y = NewCustomer(api);
        (await HoldSeatsAsync(client, x, showtime, [seats[2]])).StatusCode.ShouldBe(HttpStatusCode.Created);
        var response = await HoldSeatsAsync(client, y, showtime, seats);
        return (response, seats, y.Id);
    }
}
