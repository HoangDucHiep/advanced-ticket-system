using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using TicketSystem.Testing;

namespace TicketSystem.IdentityAccess.Tests.Integration;

/// <summary>POST /api/auth/register (FR-33): always a Customer, email unique, password never returned.</summary>
public sealed class RegisterTests(ContainersFixture containers) : IdentityTestBase(containers)
{
    [Fact]
    public async Task Register_valid_returns_201_customer()
    {
        await using var app = CreateApi();
        var client = app.CreateClient();

        // The extra "role" field is ignored: nobody can choose a role at registration.
        var response = await client.PostAsJsonAsync(
            "/api/auth/register", new { email = "Alice@Example.COM", password = Password, role = "Administrator" });

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var body = await ReadAsync(response);
        body.EnumerateObject().Select(p => p.Name).Order().ShouldBe(["email", "id", "role"]);
        body.GetProperty("email").GetString().ShouldBe("alice@example.com");
        body.GetProperty("role").GetString().ShouldBe("Customer");
        var id = body.GetProperty("id").GetGuid();

        var stored = await ScalarAsync<string>("SELECT password_hash FROM identity.users WHERE id = @id", ("id", id));
        stored.ShouldNotBeNull();
        stored.ShouldNotContain(Password);
        stored.ShouldStartWith("AQAAAA"); // ASP.NET Core PasswordHasher v3 (PBKDF2) format
        (await ScalarAsync<string>("SELECT role FROM identity.users WHERE id = @id", ("id", id))).ShouldBe("Customer");
    }

    [Fact]
    public async Task Register_email_taken_returns_409()
    {
        await using var app = CreateApi();
        var client = app.CreateClient();
        (await RegisterAsync(client, "alice@example.com")).StatusCode.ShouldBe(HttpStatusCode.Created);

        var response = await RegisterAsync(client, "ALICE@example.com"); // the same address, spelled differently

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        var body = await ReadAsync(response);
        body.GetProperty("code").GetString().ShouldBe("EMAIL_TAKEN");
        body.GetProperty("action").GetString().ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    [Trait("Category", "Concurrency")]
    public async Task Register_same_email_concurrently_one_wins()
    {
        await using var app = CreateApi();
        var client = app.CreateClient();
        await RegisterAsync(client, "warmup@example.com"); // pay the one-time startup cost before the race

        var results = await ConcurrencyRunner.RunAsync(parallelism: 20, rounds: 3, async (round, _) =>
        {
            var response = await RegisterAsync(client, $"race{round}@example.com");
            var code = response.IsSuccessStatusCode ? null : (await ReadAsync(response)).GetProperty("code").GetString();
            return (Round: round, Status: response.StatusCode, Code: code);
        });

        foreach (var round in results.GroupBy(r => r.Round))
        {
            round.Count(r => r.Status == HttpStatusCode.Created).ShouldBe(1, $"round {round.Key}: exactly one registration wins");
            round.Where(r => r.Status != HttpStatusCode.Created)
                .ShouldAllBe(r => r.Status == HttpStatusCode.Conflict && r.Code == "EMAIL_TAKEN", $"round {round.Key}: the others get 409 EMAIL_TAKEN, never 500");
            (await ScalarAsync<long>("SELECT count(*) FROM identity.users WHERE email = @email", ("email", $"race{round.Key}@example.com")))
                .ShouldBe(1);
        }
    }

    [Fact]
    public async Task Register_short_password_returns_400()
    {
        await using var app = CreateApi();

        var response = await RegisterAsync(app.CreateClient(), "alice@example.com", password: "123456789"); // 9 characters

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ReadAsync(response)).GetProperty("code").GetString().ShouldBe("VALIDATION_FAILED");
        (await ScalarAsync<long>("SELECT count(*) FROM identity.users")).ShouldBe(0);
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("")]
    public async Task Register_invalid_email_returns_400(string email)
    {
        await using var app = CreateApi();

        var response = await RegisterAsync(app.CreateClient(), email);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ReadAsync(response)).GetProperty("code").GetString().ShouldBe("VALIDATION_FAILED");
    }

    [Fact]
    public async Task Register_missing_fields_returns_400()
    {
        await using var app = CreateApi();

        var response = await app.CreateClient().PostAsJsonAsync("/api/auth/register", new { });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var body = await ReadAsync(response);
        body.GetProperty("code").GetString().ShouldBe("VALIDATION_FAILED");
        body.ValueKind.ShouldBe(JsonValueKind.Object);
    }
}
