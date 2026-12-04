using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;

using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

using Shouldly;

using TicketSystem.Shared.Abstractions.Results;
using TicketSystem.Shared.Infrastructure.Web;

namespace TicketSystem.IntegrationTests.Web;

/// <summary>
/// M0-05 — every error leaving the API has one shape: <c>application/problem+json</c> with <c>code</c>,
/// <c>title</c>, <c>action</c>, <c>traceId</c> (FR-36, B4, B15). Expected values come from
/// <c>api-contract.md</c> and the B4 table, not from the production code.
/// </summary>
public sealed class WebFoundationTests(WebFoundationFactory factory) : IClassFixture<WebFoundationFactory>
{
    private const string ProblemJson = "application/problem+json";
    private const string Probe = "/api/WebProbe";

    private readonly HttpClient _client = factory.CreateClient();

    [Theory]
    [InlineData(ErrorType.Validation, HttpStatusCode.BadRequest)]
    [InlineData(ErrorType.Unauthorized, HttpStatusCode.Unauthorized)]
    [InlineData(ErrorType.Forbidden, HttpStatusCode.Forbidden)]
    [InlineData(ErrorType.NotFound, HttpStatusCode.NotFound)]
    [InlineData(ErrorType.Conflict, HttpStatusCode.Conflict)]
    [InlineData(ErrorType.BusinessRule, HttpStatusCode.UnprocessableEntity)]
    public async Task Result_failure_maps_status_by_error_type(ErrorType type, HttpStatusCode expected)
    {
        var response = await _client.GetAsync($"{Probe}/failures/{type}");

        response.StatusCode.ShouldBe(expected);
        response.Content.Headers.ContentType?.MediaType.ShouldBe(ProblemJson);
        (await ReadJson(response)).GetProperty("code").GetString().ShouldBe($"PROBE_{type.ToString().ToUpperInvariant()}");
    }

    [Fact]
    public async Task Problem_body_has_code_title_action_traceid()
    {
        var response = await _client.GetAsync($"{Probe}/failures/{ErrorType.Conflict}");
        var body = await ReadJson(response);

        body.GetProperty("code").GetString().ShouldBe("PROBE_CONFLICT");
        body.GetProperty("title").GetString().ShouldBe("Probe Conflict");
        body.GetProperty("action").GetString().ShouldBe("Do the next thing.");
        body.GetProperty("status").GetInt32().ShouldBe(409);
        // api-contract.md: type = https://errors.ticket.local/<kebab-case of code>
        body.GetProperty("type").GetString().ShouldBe("https://errors.ticket.local/probe-conflict");
        body.GetProperty("traceId").GetString().ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Extensions_appear_top_level()
    {
        var response = await _client.GetAsync($"{Probe}/seats-unavailable");
        var body = await ReadJson(response);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        body.TryGetProperty("extensions", out _).ShouldBeFalse("extensions must be flattened into the root");
        body.GetProperty("unavailableSeatIds").EnumerateArray()
            .Select(id => id.GetGuid())
            .ShouldBe([WebProbeController.SeatA, WebProbeController.SeatB]);
        body.GetProperty("type").GetString().ShouldBe("https://errors.ticket.local/seats-unavailable");
    }

    [Fact]
    public async Task Unhandled_exception_returns_500_internal_error()
    {
        var response = await _client.GetAsync($"{Probe}/boom");
        var raw = await response.Content.ReadAsStringAsync();

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        response.Content.Headers.ContentType?.MediaType.ShouldBe(ProblemJson);
        var body = JsonDocument.Parse(raw).RootElement;
        body.GetProperty("code").GetString().ShouldBe("INTERNAL_ERROR");
        body.GetProperty("action").GetString().ShouldNotBeNullOrWhiteSpace();
        body.GetProperty("traceId").GetString().ShouldNotBeNullOrWhiteSpace();

        raw.ShouldNotContain("hunter2");
        raw.ShouldNotContain(nameof(InvalidOperationException));
        raw.ShouldNotContain(nameof(WebProbeController.Boom)); // a stack trace would name the action
    }

    [Fact]
    public async Task Dataannotations_failure_returns_400_validation_failed()
    {
        var response = await _client.PostAsJsonAsync($"{Probe}/validated", new { seatCount = 9 });
        var body = await ReadJson(response);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.ShouldBe(ProblemJson);
        body.GetProperty("code").GetString().ShouldBe("VALIDATION_FAILED");
        body.GetProperty("action").GetString().ShouldNotBeNullOrWhiteSpace();
        body.GetProperty("traceId").GetString().ShouldNotBeNullOrWhiteSpace();

        var fields = body.GetProperty("errors").EnumerateObject().Select(e => e.Name).ToList();
        fields.ShouldContain(f => f.Equals("name", StringComparison.OrdinalIgnoreCase));
        fields.ShouldContain(f => f.Equals("seatCount", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Unknown_route_returns_404_problem_json()
    {
        var response = await _client.GetAsync("/api/no-such-route");

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType.ShouldBe(ProblemJson);
        var body = await ReadJson(response);
        body.GetProperty("status").GetInt32().ShouldBe(404);
        body.GetProperty("traceId").GetString().ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Json_is_camelcase_with_string_enums()
    {
        var response = await _client.GetAsync($"{Probe}/snapshot");
        var body = await ReadJson(response);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        body.EnumerateObject().Select(p => p.Name).ShouldBe(["id", "status", "startsAt", "seatCount"], ignoreOrder: true);

        var status = body.GetProperty("status");
        status.ValueKind.ShouldBe(JsonValueKind.String);
        status.GetString().ShouldBe("OnSale", StringCompareShould.IgnoreCase);

        var startsAt = body.GetProperty("startsAt").GetString()!;
        Regex.IsMatch(startsAt, @"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(\.\d+)?(Z|[+-]\d{2}:\d{2})$")
            .ShouldBeTrue($"'{startsAt}' is not ISO-8601 with an offset");
        DateTimeOffset.Parse(startsAt, CultureInfo.InvariantCulture).ShouldBe(WebProbeController.SampleSnapshot.StartsAt);
    }

    [Fact]
    public async Task ApiControllerBase_maps_result_in_one_place()
    {
        var created = await _client.PostAsync($"{Probe}/snapshots?fail=false", content: null);

        created.StatusCode.ShouldBe(HttpStatusCode.Created, "the controller, not the base, chooses the success status");
        created.Headers.Location?.ToString().ShouldBe($"/api/WebProbe/snapshots/{WebProbeController.SampleSnapshot.Id}");
        (await ReadJson(created)).GetProperty("id").GetGuid().ShouldBe(WebProbeController.SampleSnapshot.Id);

        var failed = await _client.PostAsync($"{Probe}/snapshots?fail=true", content: null);

        failed.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        failed.Content.Headers.ContentType?.MediaType.ShouldBe(ProblemJson);
        (await ReadJson(failed)).GetProperty("code").GetString().ShouldBe("PROBE_BUSINESSRULE");
    }

    [Fact]
    public async Task OpenApi_document_lists_endpoints_and_problem_json()
    {
        var response = await _client.GetAsync("/openapi/v1.json");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var paths = (await ReadJson(response)).GetProperty("paths");

        var probePaths = paths.EnumerateObject()
            .Where(p => p.Name.StartsWith(Probe, StringComparison.OrdinalIgnoreCase))
            .ToList();
        probePaths.ShouldNotBeEmpty();

        var errorResponses = probePaths
            .SelectMany(path => path.Value.EnumerateObject())                  // operations: get, post, ...
            .SelectMany(operation => operation.Value.GetProperty("responses").EnumerateObject())
            .Where(r => int.TryParse(r.Name, out var status) && status >= 400)
            .ToList();
        errorResponses.ShouldNotBeEmpty("every endpoint should describe its error responses");

        foreach (var error in errorResponses)
        {
            var contentTypes = error.Value.GetProperty("content").EnumerateObject().Select(c => c.Name).ToList();
            contentTypes.ShouldContain(ProblemJson, $"response {error.Name}");
            contentTypes.ShouldNotContain("application/json", $"response {error.Name}");
        }
    }

    [Fact]
    public async Task OpenApi_in_development_and_hidden_elsewhere_by_default()
    {
        (await _client.GetAsync("/scalar/v1")).StatusCode.ShouldBe(HttpStatusCode.OK);

        await using var production = new WebFoundationFactory { EnvironmentName = "Production" };
        var client = production.CreateClient();

        (await client.GetAsync("/openapi/v1.json")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await client.GetAsync("/scalar/v1")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task OpenApi_public_in_production_when_the_setting_says_so()
    {
        await using var production = new WebFoundationFactory
        {
            EnvironmentName = "Production",
            Settings = new Dictionary<string, string> { [OpenApiExtensions.PublicSettingKey] = "true" },
        };
        var client = production.CreateClient();

        (await client.GetAsync("/openapi/v1.json")).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await client.GetAsync("/scalar/v1")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public void TimeProvider_is_registered()
    {
        factory.Services.GetRequiredService<TimeProvider>().ShouldBeSameAs(TimeProvider.System);

        var fake = new FakeTimeProvider(new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero));
        using var faked = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(fake)));

        faked.Services.GetRequiredService<TimeProvider>().ShouldBeSameAs(fake);

        // B10: the platform type, not a home-grown clock.
        typeof(Program).Assembly.GetTypes()
            .Concat(typeof(Shared.Infrastructure.Web.ApiControllerBase).Assembly.GetTypes())
            .Concat(typeof(Result).Assembly.GetTypes())
            .Where(t => t.Name is "IClock" or "ISystemClock" or "IDateTimeProvider")
            .ShouldBeEmpty();
    }

    private static async Task<JsonElement> ReadJson(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
}
