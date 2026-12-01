using System.Net.Http.Headers;
using System.Net.Http.Json;

using TicketSystem.Testing;
using TicketSystem.Testing.Sample;

namespace TicketSystem.IntegrationTests.Foundation;

/// <summary>
/// Base of the tests that use the shared containers: the data of the previous test is deleted before each test
/// (B18), and a few helpers talk to the sample module.
/// </summary>
[Collection(ContainersCollection.Name)]
public abstract class FoundationTestBase(ContainersFixture containers) : IAsyncLifetime
{
    protected ContainersFixture Containers { get; } = containers;

    public Task InitializeAsync() => Containers.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    /// <summary>A host with the sample module, wired to the containers.</summary>
    protected ApiFactory CreateApi(string? unsafeVariant = null) =>
        new ApiFactory(Containers) { UnsafeVariant = unsafeVariant }.WithSampleModule();

    protected Task SeedSeatAsync(string label) =>
        SampleModules.SeedSeatAsync(Containers.PostgresConnectionString, label);

    protected Task<T?> ScalarAsync<T>(string sql, params (string Name, object Value)[] parameters) =>
        TestSql.ScalarAsync<T>(Containers.PostgresConnectionString, sql, parameters);

    protected Task<long> CountAsync(string qualifiedTable) =>
        TestSql.CountAsync(Containers.PostgresConnectionString, qualifiedTable);

    /// <summary>Sends <c>POST api/SampleSeats/claims</c> with an optional bearer token.</summary>
    protected static async Task<HttpResponseMessage> ClaimAsync(HttpClient client, string? token, object body)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/SampleSeats/claims")
        {
            Content = JsonContent.Create(body),
        };
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return await client.SendAsync(request);
    }

    protected static Task<HttpResponseMessage> ClaimAsync(HttpClient client, string? token, string seatLabel) =>
        ClaimAsync(client, token, new { seatLabel });
}
