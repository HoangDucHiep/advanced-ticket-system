using Shouldly;

using TicketSystem.Testing;

namespace TicketSystem.IntegrationTests.Foundation;

/// <summary>
/// B18: data is reset between tests, schema and migration history survive. Red if data leaks from one test to the
/// next, or if the reset also deletes the history table (the next migrate would recreate existing tables).
/// </summary>
[Collection(ContainersCollection.Name)]
public sealed class RespawnTests(ContainersFixture containers) : FoundationTestBase(containers)
{
    [Theory]
    [InlineData("first")]
    [InlineData("second")]
    public async Task Respawn_resets_data_between_tests(string run)
    {
        // Both runs insert the SAME seat. The label has a unique index, so if the first run leaked, the second throws.
        await SeedSeatAsync("Z9");
        (await CountAsync("sample_seats.seats")).ShouldBe(1, $"run {run}: only this run's seat may exist");

        // An explicit reset in the middle of a test, then proof that schema and migration history are intact.
        await Containers.ResetAsync();

        (await CountAsync("sample_seats.seats")).ShouldBe(0);
        foreach (var schema in new[] { "sample_seats", "sample_audit" })
        {
            (await CountAsync($"{schema}.__ef_migrations_history")).ShouldBe(
                1, $"the migration history of {schema} must survive a reset");
        }

        // The schema still works: the table accepts the same insert again.
        await SeedSeatAsync("Z9");
        (await CountAsync("sample_seats.seats")).ShouldBe(1);
    }
}
