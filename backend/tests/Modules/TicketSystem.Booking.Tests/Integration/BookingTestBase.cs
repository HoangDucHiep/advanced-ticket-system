using System.Net;

using TicketSystem.Testing;
using TicketSystem.Testing.Scenarios;

namespace TicketSystem.Booking.Tests.Integration;

/// <summary>
/// Base of the integration tests of Booking: the shared showtime scenario of <see cref="ScenarioTestBase"/> plus the
/// scenario of the all-or-nothing test.
/// </summary>
public abstract class BookingTestBase(ContainersFixture containers) : ScenarioTestBase(containers)
{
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
