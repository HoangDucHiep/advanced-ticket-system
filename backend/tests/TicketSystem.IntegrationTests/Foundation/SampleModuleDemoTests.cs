using System.Net;
using System.Text.Json;

using Microsoft.Extensions.DependencyInjection;

using Shouldly;

using TicketSystem.IdentityAccess.Contracts;
using TicketSystem.Testing;
using TicketSystem.Testing.Sample.Audit;

namespace TicketSystem.IntegrationTests.Foundation;

/// <summary>
/// The M0 demo: one request walks through the whole stack on the sample module that exists only in test code
/// (problem+json B4, logs B17, auth B16, handler B6, transaction B7, events B13). Expected values come from
/// <c>api-contract.md</c> and the building blocks, not from the production code.
/// </summary>
[Collection(ContainersCollection.Name)]
public sealed class SampleModuleDemoTests(ContainersFixture containers) : FoundationTestBase(containers)
{
    // W3C trace-id: 32 lowercase hex digits; Serilog writes the same value as "@tr" (api-contract.md, B4d).
    private const string TraceIdPattern = "^[0-9a-f]{32}$";

    [Fact]
    public async Task Demo_invalid_request_returns_400_with_traceid_in_log()
    {
        await using var app = CreateApi();

        var response = await ClaimAsync(app.CreateClient(), app.Tokens.For(Roles.Customer), new { });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        body.GetProperty("code").GetString().ShouldBe("VALIDATION_FAILED");
        var traceId = body.GetProperty("traceId").GetString()!;
        traceId.ShouldMatch(TraceIdPattern);

        // WaitForAsync parses every captured line as JSON, so a log that is not JSON fails here too.
        var line = await app.Sink.WaitForAsync(
            json => json.TryGetProperty("@tr", out var tr) && tr.GetString() == traceId,
            because: $"with @tr = {traceId}");
        line.GetProperty("StatusCode").GetInt32().ShouldBe(400);
    }

    [Fact]
    public async Task Demo_business_error_returns_409()
    {
        await SeedSeatAsync("A1");
        await using var app = CreateApi();
        var client = app.CreateClient();

        (await ClaimAsync(client, app.Tokens.For(Roles.Customer), "A1")).StatusCode.ShouldBe(HttpStatusCode.OK);
        var second = await ClaimAsync(client, app.Tokens.For(Roles.Customer), "A1");

        second.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        second.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        var body = JsonDocument.Parse(await second.Content.ReadAsStringAsync()).RootElement;
        body.GetProperty("code").GetString().ShouldBe("SEAT_ALREADY_CLAIMED");
        body.GetProperty("action").GetString().ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Demo_domain_event_published_in_transaction()
    {
        await SeedSeatAsync("A1");
        await SeedSeatAsync("A2");
        await using var app = CreateApi();
        var client = app.CreateClient();
        var userId = Guid.CreateVersion7();
        var token = app.Tokens.For(Roles.Customer, userId);

        // Success: aggregate event -> translator -> integration event -> second module, all committed together.
        (await ClaimAsync(client, token, "A1")).StatusCode.ShouldBe(HttpStatusCode.OK);

        (await ScalarAsync<Guid?>("SELECT claimed_by FROM sample_seats.seats WHERE label = 'A1'")).ShouldBe(userId);
        (await CountAsync("sample_audit.entries")).ShouldBe(1, "the second module heard about the claim");
        (await ScalarAsync<string>("SELECT subject FROM sample_audit.entries")).ShouldBe("A1");

        // Failure in the second module: both modules roll back, including the row the audit module already wrote.
        app.Services.GetRequiredService<AuditFailureSwitch>().FailNext = true;
        var failed = await ClaimAsync(client, token, "A2");

        failed.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        (await ScalarAsync<Guid?>("SELECT claimed_by FROM sample_seats.seats WHERE label = 'A2'"))
            .ShouldBeNull("the claim must roll back when the event handler of another module fails");
        (await CountAsync("sample_audit.entries")).ShouldBe(1, "the failed claim left no audit row");
    }

    [Fact]
    public async Task Demo_role_policy_401_403()
    {
        await SeedSeatAsync("A1");
        await using var app = CreateApi();
        var client = app.CreateClient();

        (await ClaimAsync(client, token: null, "A1")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await ClaimAsync(client, "not-a-token", "A1")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await ClaimAsync(client, app.Tokens.For(Roles.Administrator), "A1")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await CountAsync("sample_audit.entries")).ShouldBe(0, "a refused request must not run the use case");

        // Control: the right role gets through, so the refusals above come from the policy and nothing else.
        (await ClaimAsync(client, app.Tokens.For(Roles.Customer), "A1")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
