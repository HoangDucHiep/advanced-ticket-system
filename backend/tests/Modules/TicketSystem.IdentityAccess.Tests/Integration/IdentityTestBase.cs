using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using TicketSystem.Testing;

namespace TicketSystem.IdentityAccess.Tests.Integration;

/// <summary>
/// Base of the integration tests: real Postgres from the shared containers, data of the previous test deleted before
/// each test (B18), and a host with the real role contract and the migrations applied at startup.
/// </summary>
[Collection(ContainersFixture.CollectionName)]
public abstract class IdentityTestBase(ContainersFixture containers) : IAsyncLifetime
{
    protected const string Password = "correct-horse-battery";

    protected ContainersFixture Containers { get; } = containers;

    public Task InitializeAsync() => Containers.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    /// <summary>A host on the containers that migrates at startup, uses the REAL role provider and has <see cref="AdminController"/>.</summary>
    protected ApiFactory CreateApi() =>
        new ApiFactory(Containers) { MigrateOnStartup = true, UseRealRoleProvider = true }
            .WithApplicationPart(typeof(AdminController).Assembly);

    protected static Task<HttpResponseMessage> RegisterAsync(HttpClient client, string email, string password = Password) =>
        client.PostAsJsonAsync("/api/auth/register", new { email, password });

    protected static Task<HttpResponseMessage> LoginAsync(HttpClient client, string email, string password = Password) =>
        client.PostAsJsonAsync("/api/auth/login", new { email, password });

    /// <summary>Sends a GET with an optional bearer token.</summary>
    protected static async Task<HttpResponseMessage> GetAsync(HttpClient client, string url, string? token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return await client.SendAsync(request);
    }

    /// <summary>Registers a Customer and logs in; returns the user id and an access token.</summary>
    protected static async Task<(Guid Id, string Token)> RegisterAndLoginAsync(HttpClient client, string email)
    {
        var registered = await RegisterAsync(client, email);
        registered.EnsureSuccessStatusCode();
        var id = (await ReadAsync(registered)).GetProperty("id").GetGuid();

        var login = await LoginAsync(client, email);
        login.EnsureSuccessStatusCode();
        return (id, (await ReadAsync(login)).GetProperty("accessToken").GetString()!);
    }

    protected static async Task<JsonElement> ReadAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    /// <summary>Changes the role the way an administrator will (M2-04): new role and a higher <c>role_version</c>.</summary>
    protected Task ChangeRoleAsync(Guid userId, string role) =>
        TestSql.ExecuteAsync(
            Containers.PostgresConnectionString,
            "UPDATE identity.users SET role = @role, role_version = role_version + 1 WHERE id = @id",
            ("role", role),
            ("id", userId));

    protected Task<T?> ScalarAsync<T>(string sql, params (string Name, object Value)[] parameters) =>
        TestSql.ScalarAsync<T>(Containers.PostgresConnectionString, sql, parameters);
}
