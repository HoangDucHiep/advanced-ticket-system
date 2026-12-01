using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using Microsoft.IdentityModel.Tokens;

using Shouldly;

using TicketSystem.IdentityAccess.Contracts;
using TicketSystem.Testing.Auth;

namespace TicketSystem.IntegrationTests.Auth;

/// <summary>
/// M0-06 — JWT bearer authentication, role policies and <c>ICurrentUser</c> (FR-33, B16). The token only says who
/// the caller is; the role always comes from the role contract, so revoking a role works on the next request (BR-26).
/// </summary>
public sealed class AuthTests
{
    private const string AdminOnly = "/api/AuthProbe/admin-only";
    private const string CustomerOnly = "/api/AuthProbe/customer-only";
    private const string Me = "/api/AuthProbe/me";

    private static readonly Guid UserId = Guid.Parse("c7d2b1a0-4e5f-4a6b-9c8d-1e2f3a4b5c6d");

    [Fact]
    public async Task No_token_returns_401_problem_json()
    {
        await using var app = new AuthFactory();

        var response = await app.CreateClient().GetAsync(AdminOnly);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        body.GetProperty("code").GetString().ShouldBe("UNAUTHENTICATED");
        body.GetProperty("traceId").GetString().ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Wrong_role_returns_403()
    {
        await using var app = new AuthFactory();
        app.RoleProvider.SetRole(UserId, Roles.Customer);

        var response = await GetAsync(app, AdminOnly, TestJwt.Create(UserId));

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
    }

    [Fact]
    public async Task Right_role_returns_200()
    {
        await using var app = new AuthFactory();
        app.RoleProvider.SetRole(UserId, Roles.Administrator);

        var response = await GetAsync(app, AdminOnly, TestJwt.Create(UserId));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task User_without_a_role_returns_403()
    {
        await using var app = new AuthFactory(); // the fake knows nobody: the contract answers null

        var response = await GetAsync(app, CustomerOnly, TestJwt.Create(UserId));

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Role_change_visible_on_next_request()
    {
        await using var app = new AuthFactory();
        var token = TestJwt.Create(UserId); // one token for the whole test

        app.RoleProvider.SetRole(UserId, Roles.Administrator);
        (await GetAsync(app, AdminOnly, token)).StatusCode.ShouldBe(HttpStatusCode.OK);

        app.RoleProvider.SetRole(UserId, Roles.Customer); // revoked
        (await GetAsync(app, AdminOnly, token)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        app.RoleProvider.SetRole(UserId, Roles.Administrator); // granted again
        (await GetAsync(app, AdminOnly, token)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Role_claim_in_token_is_ignored()
    {
        await using var app = new AuthFactory();
        app.RoleProvider.SetRole(UserId, Roles.Customer);
        var token = TestJwt.Create(UserId, roleClaim: Roles.Administrator);

        (await GetAsync(app, AdminOnly, token)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        var me = await ReadMe(await GetAsync(app, Me, token));
        me.Role.ShouldBe(Roles.Customer);
    }

    [Theory]
    [InlineData("expired")]
    [InlineData("wrong-key")]
    [InlineData("wrong-issuer")]
    [InlineData("wrong-audience")]
    [InlineData("wrong-algorithm")]
    [InlineData("garbage")]
    public async Task Invalid_token_returns_401(string flaw)
    {
        await using var app = new AuthFactory();
        app.RoleProvider.SetRole(UserId, Roles.Administrator); // the role would pass: only the token is wrong

        var token = flaw switch
        {
            "expired" => TestJwt.Create(UserId, lifetime: TimeSpan.FromMinutes(-10)),
            "wrong-key" => TestJwt.Create(UserId, signingKey: "another-signing-key-another-signing-key-another-signing-key-0123456789"),
            "wrong-issuer" => TestJwt.Create(UserId, issuer: "someone-else"),
            "wrong-audience" => TestJwt.Create(UserId, audience: "another-api"),
            "wrong-algorithm" => TestJwt.Create(UserId, algorithm: SecurityAlgorithms.HmacSha512),
            _ => "not-a-jwt",
        };

        var response = await GetAsync(app, AdminOnly, token);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
    }

    [Fact]
    public async Task CurrentUser_exposes_id_and_role()
    {
        await using var app = new AuthFactory();
        app.RoleProvider.SetRole(UserId, Roles.GateStaff);

        var me = await ReadMe(await GetAsync(app, Me, TestJwt.Create(UserId)));

        me.IsAuthenticated.ShouldBeTrue();
        me.UserId.ShouldBe(UserId);
        me.Role.ShouldBe(Roles.GateStaff);
    }

    [Fact]
    public async Task CurrentUser_is_anonymous_without_a_token()
    {
        await using var app = new AuthFactory();

        var response = await app.CreateClient().GetAsync("/api/AuthProbe/anonymous");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var me = await ReadMe(response);
        me.IsAuthenticated.ShouldBeFalse();
        me.UserId.ShouldBeNull();
    }

    [Fact]
    public async Task Endpoint_without_a_policy_stays_public()
    {
        await using var app = new AuthFactory();

        var response = await app.CreateClient().GetAsync("/api/PublicProbe/open");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData("Jwt:SigningKey", "too-short")]
    [InlineData("Jwt:SigningKey", "")]
    [InlineData("Jwt:Issuer", "")]
    [InlineData("Jwt:Audience", "")]
    public void Invalid_jwt_options_fail_at_startup(string setting, string value)
    {
        using var app = new AuthFactory(new Dictionary<string, string> { [setting] = value });

        // The host must refuse to start; it must not boot and fail on the first request.
        var failure = Should.Throw<Exception>(() => app.CreateClient());

        failure.ToString().ShouldContain("Jwt");
    }

    [Fact]
    public void Role_names_match_the_glossary()
    {
        // GLOSSARY.md: the four roles; the names are the identifiers used in code, JWT-free policies and the database.
        Roles.All.ShouldBe(["Customer", "TheaterManager", "GateStaff", "Administrator"], ignoreOrder: true);
    }

    private static Task<HttpResponseMessage> GetAsync(AuthFactory app, string path, string token)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return app.CreateClient().SendAsync(request);
    }

    private static async Task<MeResponse> ReadMe(HttpResponseMessage response)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<MeResponse>(
            new JsonSerializerOptions(JsonSerializerDefaults.Web)))!;
    }
}
