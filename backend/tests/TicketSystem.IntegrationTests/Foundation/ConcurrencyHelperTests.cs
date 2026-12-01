using System.Net;

using Shouldly;

using TicketSystem.IdentityAccess.Contracts;
using TicketSystem.Testing;
using TicketSystem.Testing.Sample;

namespace TicketSystem.IntegrationTests.Foundation;

/// <summary>B18 and concurrency.md: the helper that makes requests overlap, and the negative control that proves it matters.</summary>
[Collection(ContainersCollection.Name)]
public sealed class ConcurrencyHelperTests(ContainersFixture containers) : FoundationTestBase(containers)
{
    private const int Parallelism = 4;
    private const int Rounds = 5;

    [Fact]
    [Trait("Category", "Concurrency")]
    public async Task Concurrency_helper_overlaps_requests()
    {
        const int parallelism = 8;
        const int rounds = 5;

        var run = await ConcurrencyRunner.RunWithStatsAsync(parallelism, rounds, async (round, worker) =>
        {
            await Task.Delay(50); // long enough that every call of the round is still running when the last one starts
            return (round, worker);
        });

        run.Results.Count.ShouldBe(parallelism * rounds);
        run.Results.Distinct().Count().ShouldBe(parallelism * rounds, "every (round, worker) pair ran exactly once");
        run.Rounds.Count.ShouldBe(rounds);
        for (var round = 0; round < rounds; round++)
        {
            run.Rounds[round].MaxInFlight.ShouldBe(
                parallelism, $"round {round}: all {parallelism} calls must be in flight at the same moment");
            run.Rounds[round].StartSpread.ShouldBeLessThan(
                TimeSpan.FromMilliseconds(50), $"round {round}: the barrier releases all calls together");
        }
    }

    [Fact]
    [Trait("Category", "Concurrency")]
    public async Task UnsafeVariant_flag_switches_mechanism()
    {
        // Correct mechanism (FOR UPDATE): exactly one claim wins every round, the others get 409.
        var correct = await ClaimConcurrentlyAsync(unsafeVariant: null);
        correct.Count.ShouldBe(Parallelism * Rounds);
        for (var round = 0; round < Rounds; round++)
        {
            var statuses = correct.Where(r => r.Round == round).Select(r => r.Status).ToList();
            statuses.Count(s => s == HttpStatusCode.OK).ShouldBe(1, $"round {round}: one winner");
            statuses.Count(s => s == HttpStatusCode.Conflict).ShouldBe(Parallelism - 1, $"round {round}: the rest conflict");
        }

        // Negative control: the flag swaps in read-then-write. The same scenario now lets several claims through,
        // so a test written like the one above would be RED for this variant. We assert exactly that.
        await Containers.ResetAsync();
        var broken = await ClaimConcurrentlyAsync(UnsafeVariants.SeatReadThenWrite);
        broken.Count.ShouldBe(Parallelism * Rounds);
        var winners = broken.Count(r => r.Status == HttpStatusCode.OK);
        winners.ShouldBeGreaterThan(Rounds, "the unsafe variant must let more than one claim win per seat");
    }

    [Fact]
    public async Task Unknown_unsafe_variant_is_rejected()
    {
        // A typo in the flag must not silently run the correct mechanism and make a negative control pass for nothing.
        await using var app = CreateApi("no-such-variant");
        await SeedSeatAsync("A1");

        var response = await ClaimAsync(app.CreateClient(), app.Tokens.For(Roles.Customer), "A1");

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
    }

    private async Task<IReadOnlyList<(int Round, HttpStatusCode Status)>> ClaimConcurrentlyAsync(string? unsafeVariant)
    {
        for (var round = 0; round < Rounds; round++)
        {
            await SeedSeatAsync($"B{round}");
        }

        await using var app = CreateApi(unsafeVariant);
        var client = app.CreateClient();
        var tokens = Enumerable.Range(0, Parallelism).Select(_ => app.Tokens.For(Roles.Customer)).ToArray();

        // Warm the host up so the first round does not lose its overlap to JIT time.
        await SeedSeatAsync("Z1");
        (await ClaimAsync(client, tokens[0], "Z1")).StatusCode.ShouldBe(HttpStatusCode.OK);

        return await ConcurrencyRunner.RunAsync(Parallelism, Rounds, async (round, worker) =>
        {
            using var response = await ClaimAsync(client, tokens[worker], $"B{round}");
            return (round, response.StatusCode);
        });
    }
}
