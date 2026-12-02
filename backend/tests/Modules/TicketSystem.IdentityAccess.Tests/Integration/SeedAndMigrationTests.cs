using System.Net;

using Microsoft.Extensions.Options;

using Npgsql;

using TicketSystem.Shared.Infrastructure.Persistence;
using TicketSystem.Testing;

namespace TicketSystem.IdentityAccess.Tests.Integration;

/// <summary>The seed command and the first migration (B14, M1-01).</summary>
public sealed class SeedAndMigrationTests(ContainersFixture containers) : IdentityTestBase(containers)
{
    private const string SeedPassword = "seed-password-for-tests";

    private static readonly (string Email, string Role)[] Expected =
    [
        ("customer@ticket.local", "Customer"),
        ("manager@ticket.local", "TheaterManager"),
        ("gate@ticket.local", "GateStaff"),
        ("admin@ticket.local", "Administrator"),
    ];

    [Fact]
    public async Task Seed_creates_one_user_per_role_and_is_idempotent()
    {
        await using var app = new ApiFactory(Containers)
        {
            MigrateOnStartup = true,
            UseRealRoleProvider = true,
            Settings = new Dictionary<string, string> { ["Seed:Password"] = SeedPassword },
        };
        var client = app.CreateClient(); // builds the host, which migrates

        await app.Services.SeedModulesAsync();
        await app.Services.SeedModulesAsync(); // a second run changes nothing and does not fail

        (await ScalarAsync<long>("SELECT count(*) FROM identity.users")).ShouldBe(4);
        foreach (var (email, role) in Expected)
        {
            (await ScalarAsync<string>("SELECT role FROM identity.users WHERE email = @email", ("email", email))).ShouldBe(role);
        }

        // The accounts really work: the seed password is hashed like any other, and the role comes out of the database.
        var login = await LoginAsync(client, "admin@ticket.local", SeedPassword);
        login.StatusCode.ShouldBe(HttpStatusCode.OK);
        var token = (await ReadAsync(login)).GetProperty("accessToken").GetString();
        (await ReadAsync(await GetAsync(client, "/api/auth/me", token))).GetProperty("role").GetString().ShouldBe("Administrator");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("too-short")]
    public async Task Seed_without_a_valid_password_fails_and_creates_nothing(string? password)
    {
        var settings = new Dictionary<string, string>();
        if (password is not null)
        {
            settings["Seed:Password"] = password;
        }

        await using var app = new ApiFactory(Containers) { MigrateOnStartup = true, Settings = settings };
        _ = app.CreateClient();

        await Should.ThrowAsync<OptionsValidationException>(() => app.Services.SeedModulesAsync());

        (await ScalarAsync<long>("SELECT count(*) FROM identity.users")).ShouldBe(0);
    }

    [Fact]
    public async Task Migration_creates_identity_schema_from_empty_database()
    {
        var database = $"identity_migration_{Guid.NewGuid():N}";
        var admin = new NpgsqlConnectionStringBuilder(Containers.PostgresConnectionString) { Pooling = false };
        await TestSql.ExecuteAsync(admin.ConnectionString, $"CREATE DATABASE {database}");
        var empty = new NpgsqlConnectionStringBuilder(admin.ConnectionString) { Database = database }.ConnectionString;

        try
        {
            await using (var app = new ApiFactory(empty, Containers.RedisConnectionString) { MigrateOnStartup = true })
            {
                _ = app.CreateClient(); // starting the host applies the migrations to the empty database
            }

            (await TestSql.ScalarAsync<long>(empty, "SELECT count(*) FROM identity.__ef_migrations_history WHERE migration_id LIKE '%_AddUsers'")).ShouldBe(1);
            (await TestSql.ScalarAsync<long>(empty, "SELECT count(*) FROM information_schema.tables WHERE table_schema = 'identity' AND table_name IN ('users', 'role_changes')")).ShouldBe(2);

            var now = DateTimeOffset.UtcNow;
            const string insert = "INSERT INTO identity.users (id, email, password_hash, role, role_version, created_at) VALUES (@id, @email, 'hash', @role, 1, @now)";
            Task Insert(string email, string role) => TestSql.ExecuteAsync(
                empty, insert, ("id", Guid.CreateVersion7()), ("email", email), ("role", role), ("now", now));

            await Insert("ok@example.com", "Customer");
            (await Should.ThrowAsync<PostgresException>(() => Insert("Upper@Example.com", "Customer"))).ConstraintName.ShouldBe("ck_users_email_lowercase");
            (await Should.ThrowAsync<PostgresException>(() => Insert("other@example.com", "Superuser"))).ConstraintName.ShouldBe("ck_users_role");
            (await Should.ThrowAsync<PostgresException>(() => Insert("ok@example.com", "Customer"))).ConstraintName.ShouldBe("ux_users_email");

            // role_changes is append-only for the application role: no UPDATE and no DELETE privilege (the 'w' and 'd' flags).
            var acl = await TestSql.ScalarAsync<string>(empty, "SELECT relacl::text FROM pg_class WHERE oid = 'identity.role_changes'::regclass");
            acl.ShouldNotBeNull();
            var privileges = acl.Trim('{', '}').Split('=')[1].Split('/')[0];
            privileges.ShouldNotContain("w", Case.Sensitive);
            privileges.ShouldNotContain("d", Case.Sensitive);
        }
        finally
        {
            await TestSql.ExecuteAsync(admin.ConnectionString, $"DROP DATABASE IF EXISTS {database} WITH (FORCE)");
        }
    }
}
