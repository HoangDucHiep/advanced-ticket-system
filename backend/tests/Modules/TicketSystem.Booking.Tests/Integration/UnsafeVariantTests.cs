using System.Net;

using TicketSystem.Testing;

namespace TicketSystem.Booking.Tests.Integration;

/// <summary>
/// The negative controls (concurrency.md, "Đối chứng âm"): each test runs the scenario of a concurrency test with a WRONG
/// <c>ISeatInventory</c> (see <see cref="UnsafeSeatInventories"/>) and asserts the invariant is BROKEN. If one of these ever
/// goes green-for-the-right-test the matching real test proves nothing.
/// </summary>
[Trait("Category", "Concurrency")]
public sealed class UnsafeVariantTests(ContainersFixture containers) : BookingTestBase(containers)
{
    private readonly ConcurrentHoldTests _scenarios = new(containers);

    [Fact]
    public async Task ReadThenWrite_100ConcurrentRequestsSameSeat_MoreThanOneWins()
    {
        await using var scenario = await ShowtimeAsync(
            configure: UnsafeSeatInventories.UseReadThenWrite, unsafeVariant: UnsafeSeatInventories.ReadThenWriteName);

        var outcome = await _scenarios.RunSameSeatAsync(scenario);

        outcome.Created.ShouldBeGreaterThan(1, "without the status condition and the lock, overlapping requests all win the seat");
        outcome.AwaitingBookingsWithSeat.ShouldBeGreaterThan(1);
    }

    [Fact]
    public async Task PerSeatTransaction_OneSeatAlreadyTaken_LeavesOrphanHeldSeats()
    {
        await using var scenario = await ShowtimeAsync(
            configure: UnsafeSeatInventories.UsePerSeatTransaction, unsafeVariant: UnsafeSeatInventories.PerSeatTransactionName);

        var (response, seats, y) = await TakenSeatScenarioAsync(scenario);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await BookingCountAsync(y)).ShouldBe(0);
        var orphans = 0;
        foreach (var free in new[] { seats[0], seats[1], seats[3] })
        {
            if (await StatusAsync(free) == "Held")
            {
                orphans++;
            }
        }

        orphans.ShouldBe(3, "per-seat transactions commit A, B and D before C fails: the all-or-nothing rule is broken");
    }

    [Fact]
    public async Task PerSeatTransaction_OverlappingSets_LeavesOrphansOrIncompleteBookings()
    {
        await using var scenario = await ShowtimeAsync(
            rows: [new("A", 12, Standard)], configure: UnsafeSeatInventories.UsePerSeatTransaction,
            unsafeVariant: UnsafeSeatInventories.PerSeatTransactionName);

        var rounds = await _scenarios.RunOverlappingAsync(scenario, 10);

        rounds.SelectMany(round => round.Violations).ShouldNotBeEmpty();
        rounds.SelectMany(round => round.Violations).ShouldContain(violation => violation.Contains("orphan", StringComparison.Ordinal));
    }
}
