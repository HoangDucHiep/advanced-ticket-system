using System.Collections.Concurrent;

using Npgsql;

using Shouldly;

using StackExchange.Redis;

using TicketSystem.Testing;

namespace TicketSystem.IntegrationTests.Foundation;

/// <summary>
/// B18: the containers start once per collection, not once per test class. Two classes in the same collection each
/// record which containers they received; red if every class builds its own (the fixture would start twice and the
/// container ids would differ).
/// </summary>
[Collection(ContainersCollection.Name)]
public sealed class ContainersFixtureFirstTests(ContainersFixture containers)
{
    [Fact]
    public Task Fixture_starts_postgres_and_redis_once() =>
        FixtureSharing.VerifyAsync(nameof(ContainersFixtureFirstTests), containers);
}

/// <summary>The second class of the collection: it must see the same containers as <see cref="ContainersFixtureFirstTests"/>.</summary>
[Collection(ContainersCollection.Name)]
public sealed class ContainersFixtureSecondTests(ContainersFixture containers)
{
    [Fact]
    public Task Fixture_is_shared_by_other_test_classes() =>
        FixtureSharing.VerifyAsync(nameof(ContainersFixtureSecondTests), containers);
}

internal static class FixtureSharing
{
    private static readonly ConcurrentDictionary<string, (string Postgres, string Redis)> Seen = new();

    public static async Task VerifyAsync(string testClass, ContainersFixture containers)
    {
        Seen[testClass] = (containers.PostgresContainerId, containers.RedisContainerId);

        ContainersFixture.StartCount.ShouldBe(1, "one fixture start for the whole collection, not one per test class");
        Seen.Values.Select(ids => ids.Postgres).Distinct().Count().ShouldBe(1, "every class sees the same Postgres container");
        Seen.Values.Select(ids => ids.Redis).Distinct().Count().ShouldBe(1, "every class sees the same Redis container");

        // Both containers really answer.
        await using var connection = new NpgsqlConnection(containers.PostgresConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("SELECT 1", connection);
        (await command.ExecuteScalarAsync()).ShouldBe(1);

        await using var redis = await ConnectionMultiplexer.ConnectAsync(containers.RedisConnectionString);
        (await redis.GetDatabase().PingAsync()).ShouldBeLessThan(TimeSpan.FromSeconds(5));
    }
}
