using System.Net;

using TicketSystem.Testing;

namespace TicketSystem.Booking.Tests.Integration;

/// <summary>
/// Problems #1 and #2 of concurrency.md with overlap that is real (barrier), repeated, against a real Postgres. Each
/// scenario is a method that returns the facts read from the database; the test asserts the invariant HOLDS, and its
/// companion in <see cref="UnsafeVariantTests"/> runs the same scenario with a wrong mechanism and asserts it is BROKEN.
/// </summary>
[Trait("Category", "Concurrency")]
public sealed class ConcurrentHoldTests(ContainersFixture containers) : BookingTestBase(containers)
{
    public const int SameSeatRequests = 100;
    public const int OverlapCustomers = 20;
    public const int OverlapSeatsPerCustomer = 4;
    public const int OverlapRounds = 50;

    [Fact]
    public async Task HoldSeat_100ConcurrentRequestsSameSeat_ExactlyOneWins()
    {
        await using var scenario = await ShowtimeAsync();

        var outcome = await RunSameSeatAsync(scenario);

        outcome.MaxInFlight.ShouldBeGreaterThan(1);
        outcome.Others.ShouldBeEmpty(outcome.FirstError);
        outcome.Created.ShouldBe(1);
        outcome.Conflicts.ShouldBe(SameSeatRequests - 1);
        outcome.HoldIds.Count.ShouldBe(1);
        outcome.AwaitingBookingsWithSeat.ShouldBe(1);
        outcome.AllBookings.ShouldBe(1);
        outcome.HoldIds.Single().ShouldBe(outcome.WinnerBookingId);
    }

    [Fact]
    public async Task HoldSeats_OverlappingSets_NoPartialBookings()
    {
        await using var scenario = await ShowtimeAsync(rows: PoolRows);

        var rounds = await RunOverlappingAsync(scenario, OverlapRounds);

        rounds.Count.ShouldBe(OverlapRounds);
        rounds.SelectMany(round => round.Violations).ShouldBeEmpty();
        // Not vacuous: the sets overlap, so in every round some customers won and some lost.
        rounds.Sum(round => round.Created).ShouldBeGreaterThan(0);
        rounds.Sum(round => round.Conflicts).ShouldBeGreaterThan(0);
        rounds.ShouldAllBe(round => round.Created + round.Conflicts == OverlapCustomers);
    }

    private static readonly Row[] PoolRows = [new("A", 12, Standard)];

    internal sealed record SameSeatOutcome(
        int Created, int Conflicts, IReadOnlyList<HttpStatusCode> Others, int MaxInFlight,
        IReadOnlyList<Guid> HoldIds, long AwaitingBookingsWithSeat, long AllBookings, Guid WinnerBookingId, string FirstError);

    internal sealed record RoundOutcome(int Created, int Conflicts, IReadOnlyList<string> Violations);

    /// <summary>100 customers, one seat, one barrier: how many won, and what the database says.</summary>
    internal async Task<SameSeatOutcome> RunSameSeatAsync(Scenario scenario)
    {
        var (api, client, _, _, _, showtime) = scenario;
        var seat = await SeatAsync(showtime, "A1");
        var customers = Enumerable.Range(0, SameSeatRequests).Select(_ => NewCustomer(api)).ToArray();

        var run = await ConcurrencyRunner.RunWithStatsAsync(SameSeatRequests, 1, async (_, worker) =>
        {
            var response = await HoldSeatsAsync(client, customers[worker], showtime, [seat]);
            var code = response.StatusCode == HttpStatusCode.Conflict ? await CodeAsync(response) : null;
            var bookingId = response.StatusCode == HttpStatusCode.Created
                ? (await ReadAsync(response)).GetProperty("bookingId").GetGuid()
                : Guid.Empty;
            return (response.StatusCode, code, bookingId);
        });

        var created = run.Results.Where(r => r.StatusCode == HttpStatusCode.Created).ToArray();
        var conflicts = run.Results.Count(r => r.StatusCode == HttpStatusCode.Conflict && r.code == "SEATS_UNAVAILABLE");
        var others = run.Results
            .Where(r => r.StatusCode is not (HttpStatusCode.Created or HttpStatusCode.Conflict) || (r.StatusCode == HttpStatusCode.Conflict && r.code != "SEATS_UNAVAILABLE"))
            .Select(r => r.StatusCode).ToArray();

        var holdIds = (await ScalarAsync<Guid?>("SELECT hold_id FROM inventory.showtime_seats WHERE id = @seat", ("seat", seat))) is { } hold
            ? new[] { hold }
            : [];
        var awaiting = await ScalarAsync<long>(
            """
            SELECT count(*) FROM booking.bookings b
            JOIN booking.booking_lines l ON l.booking_id = b.id
            WHERE l.showtime_seat_id = @seat AND b.status = 'AwaitingPayment'
            """,
            ("seat", seat));
        var all = await ScalarAsync<long>("SELECT count(*) FROM booking.bookings");

        return new SameSeatOutcome(
            created.Length, conflicts, others, run.Rounds.Max(r => r.MaxInFlight), holdIds, awaiting, all,
            created.Length == 1 ? created[0].bookingId : Guid.Empty,
            api.Sink.Lines.FirstOrDefault(line => line.Contains("\"@l\":\"Error\"", StringComparison.Ordinal)) ?? string.Empty);
    }

    /// <summary>
    /// <see cref="OverlapCustomers"/> customers each ask for <see cref="OverlapSeatsPerCustomer"/> of the 12 seats, all at
    /// once, for <paramref name="rounds"/> rounds. Between rounds the seats and bookings are reset by SQL. Every round is
    /// checked against the database; the violations are collected, not thrown, so the companion can inspect them.
    /// </summary>
    internal async Task<IReadOnlyList<RoundOutcome>> RunOverlappingAsync(Scenario scenario, int rounds)
    {
        var (api, client, _, _, _, showtime) = scenario;
        var pool = await SeatsAsync(showtime, Enumerable.Range(1, 12).Select(n => $"A{n}").ToArray());
        var customers = Enumerable.Range(0, OverlapCustomers).Select(_ => NewCustomer(api)).ToArray();
        var outcomes = new List<RoundOutcome>();

        for (var round = 0; round < rounds; round++)
        {
            var random = new Random(1000 + round);
            var requests = customers
                .Select(_ => pool.OrderBy(_ => random.Next()).Take(OverlapSeatsPerCustomer).ToArray())
                .ToArray();

            var run = await ConcurrencyRunner.RunAsync(OverlapCustomers, 1, async (_, worker) =>
            {
                var response = await HoldSeatsAsync(client, customers[worker], showtime, requests[worker]);
                return response.StatusCode;
            });

            var violations = new List<string>();
            var created = run.Count(status => status == HttpStatusCode.Created);
            var conflicts = run.Count(status => status == HttpStatusCode.Conflict);
            if (created + conflicts != OverlapCustomers)
            {
                violations.Add($"round {round}: unexpected statuses {string.Join(",", run.Where(s => s is not (HttpStatusCode.Created or HttpStatusCode.Conflict)))}");
            }

            await CheckInvariantsAsync(round, showtime, created, violations);
            outcomes.Add(new RoundOutcome(created, conflicts, violations));
            await ResetAsync(showtime);
        }

        return outcomes;
    }

    private async Task CheckInvariantsAsync(int round, Guid showtime, int created, List<string> violations)
    {
        // A seat belongs to at most one live booking.
        var shared = await ScalarAsync<long>(
            """
            SELECT count(*) FROM (
                SELECT l.showtime_seat_id FROM booking.booking_lines l
                JOIN booking.bookings b ON b.id = l.booking_id
                WHERE b.showtime_id = @showtime AND b.status = 'AwaitingPayment'
                GROUP BY l.showtime_seat_id HAVING count(*) > 1) shared
            """,
            ("showtime", showtime));
        if (shared > 0)
        {
            violations.Add($"round {round}: {shared} seat(s) belong to more than one booking");
        }

        // Orphan: a seat Held by a hold_id that no booking line of that booking names.
        var orphans = await ScalarAsync<long>(
            """
            SELECT count(*) FROM inventory.showtime_seats s
            WHERE s.showtime_id = @showtime AND s.status = 'Held'
              AND NOT EXISTS (SELECT 1 FROM booking.booking_lines l WHERE l.booking_id = s.hold_id AND l.showtime_seat_id = s.id)
            """,
            ("showtime", showtime));
        if (orphans > 0)
        {
            violations.Add($"round {round}: {orphans} orphan Held seat(s) without a booking line");
        }

        // A booking with the wrong number of seats (it asked for OverlapSeatsPerCustomer).
        var incomplete = await ScalarAsync<long>(
            """
            SELECT count(*) FROM booking.bookings b
            WHERE b.showtime_id = @showtime
              AND (SELECT count(*) FROM booking.booking_lines l WHERE l.booking_id = b.id) <> @expected
            """,
            ("showtime", showtime), ("expected", OverlapSeatsPerCustomer));
        if (incomplete > 0)
        {
            violations.Add($"round {round}: {incomplete} booking(s) without the {OverlapSeatsPerCustomer} requested seats");
        }

        var bookings = await ScalarAsync<long>("SELECT count(*) FROM booking.bookings WHERE showtime_id = @showtime", ("showtime", showtime));
        if (bookings != created)
        {
            violations.Add($"round {round}: {created} responses were 201 but {bookings} bookings exist");
        }

        var held = await ScalarAsync<long>(
            "SELECT count(*) FROM inventory.showtime_seats WHERE showtime_id = @showtime AND status = 'Held'", ("showtime", showtime));
        if (held != created * OverlapSeatsPerCustomer)
        {
            violations.Add($"round {round}: {held} seats are Held but {created} bookings x {OverlapSeatsPerCustomer} seats were won");
        }
    }

    private async Task ResetAsync(Guid showtime)
    {
        await ExecuteAsync("TRUNCATE booking.booking_history, booking.booking_lines, booking.bookings CASCADE");
        await ExecuteAsync(
            "UPDATE inventory.showtime_seats SET status = 'Available', hold_id = NULL, held_until = NULL, version = 0 WHERE showtime_id = @showtime",
            ("showtime", showtime));
    }
}
