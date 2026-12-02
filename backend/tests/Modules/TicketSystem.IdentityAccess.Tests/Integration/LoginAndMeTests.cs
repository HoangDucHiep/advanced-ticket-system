using System.Net;
using System.Text.Json.Nodes;

using Microsoft.IdentityModel.JsonWebTokens;

using TicketSystem.IdentityAccess.Contracts;
using TicketSystem.Testing;
using TicketSystem.Testing.Auth;

namespace TicketSystem.IdentityAccess.Tests.Integration;

/// <summary>POST /api/auth/login, GET /api/auth/me and the real role contract (FR-33, BR-26, R8).</summary>
public sealed class LoginAndMeTests(ContainersFixture containers) : IdentityTestBase(containers)
{
    private const string Me = "/api/auth/me";
    private const string AdminProbe = "/api/admin/probe";

    [Fact]
    public async Task Login_wrong_password_and_unknown_email_look_same()
    {
        await using var app = CreateApi();
        var client = app.CreateClient();
        (await RegisterAsync(client, "alice@example.com")).EnsureSuccessStatusCode();

        var wrongPassword = await LoginAsync(client, "alice@example.com", "not-the-password");
        var unknownEmail = await LoginAsync(client, "nobody@example.com", Password);

        wrongPassword.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        unknownEmail.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        var first = await WithoutTraceIdAsync(wrongPassword);
        var second = await WithoutTraceIdAsync(unknownEmail);
        first["code"]?.GetValue<string>().ShouldBe("INVALID_CREDENTIALS");
        first["action"]?.GetValue<string>().ShouldNotBeNullOrWhiteSpace();
        second.ToJsonString().ShouldBe(first.ToJsonString());
    }

    [Fact]
    public async Task Login_token_is_accepted_by_auth_foundation()
    {
        await using var app = CreateApi();
        var client = app.CreateClient();
        var registered = await ReadAsync(await RegisterAsync(client, "alice@example.com"));
        var userId = registered.GetProperty("id").GetGuid();

        var response = await LoginAsync(client, "alice@example.com");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadAsync(response);
        body.EnumerateObject().Select(p => p.Name).Order().ShouldBe(["accessToken", "accessTokenExpiresAt"]); // no refresh token before M2-03
        body.GetProperty("accessTokenExpiresAt").GetDateTimeOffset().ShouldBe(app.Time.GetUtcNow().AddMinutes(15), TimeSpan.FromSeconds(1));

        // The token names the caller and nothing else: no role, signed HS256 with the key the host validates with.
        var token = new JsonWebTokenHandler().ReadJsonWebToken(body.GetProperty("accessToken").GetString());
        token.Subject.ShouldBe(userId.ToString());
        token.Alg.ShouldBe("HS256");
        token.Issuer.ShouldBe(TestJwt.Issuer);
        token.Audiences.ShouldBe([TestJwt.Audience]);
        token.Claims.Any(claim => claim.Type is "role" or "roles").ShouldBeFalse();

        // The host's own authentication (M0-06) accepts it.
        var me = await GetAsync(client, Me, body.GetProperty("accessToken").GetString());
        me.StatusCode.ShouldBe(HttpStatusCode.OK);
        var user = await ReadAsync(me);
        user.GetProperty("id").GetGuid().ShouldBe(userId);
        user.GetProperty("email").GetString().ShouldBe("alice@example.com");
        user.GetProperty("role").GetString().ShouldBe("Customer");
    }

    [Fact]
    public async Task Me_without_token_returns_401()
    {
        await using var app = CreateApi();

        (await GetAsync(app.CreateClient(), Me, token: null)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Me_reads_role_from_db_not_token()
    {
        await using var app = CreateApi();
        var client = app.CreateClient();
        var (userId, token) = await RegisterAndLoginAsync(client, "alice@example.com");
        (await ReadAsync(await GetAsync(client, Me, token))).GetProperty("role").GetString().ShouldBe("Customer");
        (await GetAsync(client, AdminProbe, token)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        await ChangeRoleAsync(userId, Roles.Administrator); // same token from here on

        (await ReadAsync(await GetAsync(client, Me, token))).GetProperty("role").GetString().ShouldBe(Roles.Administrator);
        (await GetAsync(client, AdminProbe, token)).StatusCode.ShouldBe(HttpStatusCode.OK);

        await ChangeRoleAsync(userId, Roles.Customer); // revoked: effective on the very next request (BR-26)

        (await GetAsync(client, AdminProbe, token)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Admin_route_rejects_customer_with_403()
    {
        await using var app = CreateApi();
        var client = app.CreateClient();
        var (customerId, customerToken) = await RegisterAndLoginAsync(client, "customer@example.com");
        var (adminId, adminToken) = await RegisterAndLoginAsync(client, "admin@example.com");
        await ChangeRoleAsync(adminId, Roles.Administrator);

        (await GetAsync(client, AdminProbe, customerToken)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await GetAsync(client, AdminProbe, token: null)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await GetAsync(client, AdminProbe, adminToken)).StatusCode.ShouldBe(HttpStatusCode.OK);
        customerId.ShouldNotBe(adminId);
    }

    [Fact]
    public async Task Role_provider_returns_null_for_unknown_user()
    {
        await using var app = CreateApi();
        var (_, token) = await RegisterAndLoginAsync(app.CreateClient(), "alice@example.com");
        await TestSql.ExecuteAsync(Containers.PostgresConnectionString, "DELETE FROM identity.users");

        // A valid token for a user that no longer exists: no role, so no policy passes and /me has nobody to show.
        (await GetAsync(app.CreateClient(), AdminProbe, token)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await GetAsync(app.CreateClient(), Me, token)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    private static async Task<JsonObject> WithoutTraceIdAsync(HttpResponseMessage response)
    {
        var body = JsonNode.Parse(await response.Content.ReadAsStringAsync())?.AsObject()
            ?? throw new InvalidOperationException("The response body is not a JSON object.");
        body.Remove("traceId");
        return body;
    }
}
