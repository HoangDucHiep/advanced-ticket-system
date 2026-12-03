using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using TicketSystem.IdentityAccess.Contracts;
using TicketSystem.Testing;

namespace TicketSystem.Scheduling.Tests.Integration;

/// <summary>
/// Base of the integration tests: real Postgres from the shared containers, data of the previous test deleted before
/// each test (B18), and a host that migrates every module at startup. Roles come from the fake role contract of
/// <see cref="ApiFactory"/>, so a test creates a theater manager with one call and needs no Identity data.
/// </summary>
[Collection(ContainersFixture.CollectionName)]
public abstract class SchedulingTestBase(ContainersFixture containers) : IAsyncLifetime
{
    protected ContainersFixture Containers { get; } = containers;

    public Task InitializeAsync() => Containers.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    protected ApiFactory CreateApi() => new(Containers) { MigrateOnStartup = true };

    /// <summary>A theater manager the host knows: the id is the owner of the rooms he creates.</summary>
    protected sealed record Manager(Guid Id, string Token);

    protected static Manager NewManager(ApiFactory api)
    {
        var id = Guid.CreateVersion7();
        return new Manager(id, api.Tokens.For(Roles.TheaterManager, id));
    }

    /// <summary>The start of showtimes in the tests: tomorrow, on the minute, by the clock of the host.</summary>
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

    /// <summary>Seats in rows A, B, C...: each pair is a seat type and how many seats of that type, one row per pair.</summary>
    protected static object[] Seats(params (string SeatType, int Count)[] rows) =>
    [
        .. rows.SelectMany((row, index) => Enumerable.Range(1, row.Count).Select(number => (object)new
        {
            rowLabel = ((char)('A' + index)).ToString(),
            seatNumber = number,
            seatType = row.SeatType,
        })),
    ];

    protected static object[] PricesFor(params string[] seatTypes) =>
        [.. seatTypes.Select(seatType => (object)new { seatType, amount = 90_000 })];

    protected static async Task<Guid> CreateMovieAsync(ApiFactory api, HttpClient client, int durationMinutes = 120)
    {
        var response = await SendAsync(
            client,
            HttpMethod.Post,
            "/api/admin/movies",
            api.Tokens.For(Roles.Administrator),
            new { title = "A movie", description = (string?)null, durationMinutes });
        response.EnsureSuccessStatusCode();
        return (await ReadAsync(response)).GetProperty("id").GetGuid();
    }

    protected static async Task<Guid> CreateRoomAsync(
        HttpClient client, Manager manager, string name, params object[] seats)
    {
        var response = await SendAsync(client, HttpMethod.Post, "/api/manager/rooms", manager.Token, new { name, seats });
        response.EnsureSuccessStatusCode();
        return (await ReadAsync(response)).GetProperty("id").GetGuid();
    }

    protected static Task<HttpResponseMessage> CreateShowtimeAsync(
        HttpClient client, Manager manager, Guid movieId, Guid roomId, DateTimeOffset startsAt, params object[] prices) =>
        SendAsync(
            client,
            HttpMethod.Post,
            "/api/manager/showtimes",
            manager.Token,
            new { movieId, roomId, startsAt, prices });

    protected static async Task<Guid> CreateShowtimeIdAsync(
        HttpClient client, Manager manager, Guid movieId, Guid roomId, DateTimeOffset startsAt, params object[] prices)
    {
        var response = await CreateShowtimeAsync(client, manager, movieId, roomId, startsAt, prices);
        response.EnsureSuccessStatusCode();
        return (await ReadAsync(response)).GetProperty("id").GetGuid();
    }

    protected Task<long> CountAsync(string table, string where = "true", params (string Name, object Value)[] parameters) =>
        ScalarAsync<long>($"SELECT count(*) FROM {table} WHERE {where}", parameters);

    protected Task<T?> ScalarAsync<T>(string sql, params (string Name, object Value)[] parameters) =>
        TestSql.ScalarAsync<T>(Containers.PostgresConnectionString, sql, parameters);
}
