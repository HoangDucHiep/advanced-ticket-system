using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Shouldly;

using TicketSystem.IntegrationTests.Foundation;
using TicketSystem.Shared.Infrastructure.Observability;
using TicketSystem.Testing;

namespace TicketSystem.IntegrationTests.Observability;

/// <summary>
/// M0-07 — JSON logs, correlation ID, liveness vs readiness (FR-30, B17). A user who screenshots a
/// problem+json error gives us its <c>traceId</c>; that value must lead to the request's log line.
/// </summary>
[Collection(ContainersCollection.Name)]
public sealed class ObservabilityTests(ContainersFixture containers)
{
    private readonly Dependencies deps = new(containers);

    // B17: X-Correlation-Id is 1–64 characters from [A-Za-z0-9._-]; anything else is replaced by a new id.
    private const string ValidCorrelationIdPattern = "^[A-Za-z0-9._-]{1,64}$";

    // W3C trace-id: 32 lowercase hex digits; Serilog writes the same value as "@tr" (api-contract.md, B4d).
    private const string TraceIdPattern = "^[0-9a-f]{32}$";

    [Fact]
    public async Task Live_returns_200_without_touching_dependencies()
    {
        await using var app = new ObservabilityFactory(deps.DeadPostgres, deps.DeadRedis);

        var response = await app.CreateClient().GetAsync("/health/live");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Ready_returns_200_when_dependencies_are_up()
    {
        await using var app = new ObservabilityFactory(deps.Postgres, deps.Redis);

        var response = await app.CreateClient().GetAsync("/health/ready");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Ready_returns_503_when_redis_is_down()
    {
        await using var app = new ObservabilityFactory(deps.Postgres, deps.DeadRedis);
        var client = app.CreateClient();

        (await client.GetAsync("/health/ready")).StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        (await client.GetAsync("/health/live")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Ready_returns_503_when_postgres_is_down()
    {
        await using var app = new ObservabilityFactory(deps.DeadPostgres, deps.Redis);
        var client = app.CreateClient();

        (await client.GetAsync("/health/ready")).StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        (await client.GetAsync("/health/live")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Correlation_id_is_echoed_and_generated()
    {
        await using var app = new ObservabilityFactory(deps.Postgres, deps.Redis);
        var client = app.CreateClient();
        var longestValid = new string('a', 64);

        (await SendAsync(client, "/health/live", "order-42.retry_1")).ShouldBe("order-42.retry_1");
        (await SendAsync(client, "/health/live", longestValid)).ShouldBe(longestValid);

        var first = await SendAsync(client, "/health/live", correlationId: null);
        var second = await SendAsync(client, "/health/live", correlationId: null);
        first.ShouldMatch(ValidCorrelationIdPattern);
        second.ShouldMatch(ValidCorrelationIdPattern);
        first.ShouldNotBe(second);

        // UseExceptionHandler clears response headers before writing the 500; the id must survive that.
        (await SendAsync(client, "/api/WebProbe/boom", "boom-1")).ShouldBe("boom-1");
    }

    [Fact]
    public async Task Correlation_id_is_in_log_scope()
    {
        await using var app = new ObservabilityFactory(deps.Postgres, deps.Redis);
        const string path = "/api/WebProbe/failures/NotFound";

        await SendAsync(app.CreateClient(), path, "scope-check-7");

        var line = await app.Sink.WaitForAsync(
            json => Text(json, "RequestPath") == path,
            because: $"for the request to {path}");
        Text(line, "CorrelationId").ShouldBe("scope-check-7");
    }

    [Fact]
    public async Task Problem_trace_id_is_found_in_logs()
    {
        await using var app = new ObservabilityFactory(deps.Postgres, deps.Redis);

        var response = await app.CreateClient().PostAsJsonAsync("/api/WebProbe/validated", new { seatCount = 9 });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        var traceId = body.GetProperty("traceId").GetString()!;
        traceId.ShouldMatch(TraceIdPattern);

        // WaitForAsync parses every captured line as JSON, so a non-JSON log fails here too.
        var line = await app.Sink.WaitForAsync(
            json => Text(json, "@tr") == traceId,
            because: $"with @tr = {traceId}");
        line.GetProperty("StatusCode").GetInt32().ShouldBe(400);
    }

    [Theory]
    [InlineData("<script>alert(1)</script>")]
    [InlineData("has space")]
    [InlineData("too-long-aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    public async Task Hostile_correlation_id_is_sanitized(string hostile)
    {
        await using var app = new ObservabilityFactory(deps.Postgres, deps.Redis);
        const string path = "/api/WebProbe/failures/Conflict";

        var echoed = await SendAsync(app.CreateClient(), path, hostile);

        echoed.ShouldNotBe(hostile);
        echoed.ShouldMatch(ValidCorrelationIdPattern);
        var line = await app.Sink.WaitForAsync(
            json => Text(json, "RequestPath") == path,
            because: $"for the request to {path}");
        Text(line, "CorrelationId").ShouldBe(echoed);
        app.Sink.Lines.ShouldNotContain(l => l.Contains(hostile, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Old_health_endpoint_is_gone()
    {
        await using var app = new ObservabilityFactory(deps.Postgres, deps.Redis);

        var response = await app.CreateClient().GetAsync("/health");

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    /// <summary>Sends a GET (with the header when given) and returns the X-Correlation-Id of the response.</summary>
    private static async Task<string> SendAsync(HttpClient client, string path, string? correlationId)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        if (correlationId is not null)
        {
            request.Headers.TryAddWithoutValidation(CorrelationIdMiddleware.HeaderName, correlationId);
        }

        using var response = await client.SendAsync(request);
        response.Headers.TryGetValues(CorrelationIdMiddleware.HeaderName, out var values).ShouldBeTrue(
            $"{path} answered {(int)response.StatusCode} without an {CorrelationIdMiddleware.HeaderName} header");
        return values!.Single();
    }

    private static string? Text(JsonElement json, string property) =>
        json.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}
