using Microsoft.Extensions.DependencyInjection;

using Npgsql;

using TicketSystem.Scheduling.Infrastructure;
using TicketSystem.Shared.Infrastructure.Persistence;
using TicketSystem.Testing;

namespace TicketSystem.Scheduling.Tests.Integration;

/// <summary>The seed command and the migrations of Scheduling and Inventory (B14, M1-02).</summary>
public sealed class SeedAndMigrationTests(ContainersFixture containers) : SchedulingTestBase(containers)
{
    private const string SeedPassword = "seed-password-for-tests";

    [Fact]
    public async Task Seed_creates_demo_data_with_hundred_seat_showtime()
    {
        await using var api = new ApiFactory(Containers)
        {
            MigrateOnStartup = true,
            Settings = new Dictionary<string, string> { ["Seed:Password"] = SeedPassword },
        };
        _ = api.CreateClient(); // building the host migrates every module

        await api.Services.SeedModulesAsync();
        await api.Services.SeedModulesAsync(); // a second run changes nothing and does not fail

        (await CountAsync("scheduling.movies")).ShouldBe(2);
        (await CountAsync("scheduling.rooms")).ShouldBe(2);
        (await CountAsync("scheduling.showtimes")).ShouldBe(3);
        (await CountAsync("scheduling.rooms r JOIN identity.users u ON u.id = r.owner_id", "u.email = 'manager@ticket.local'"))
            .ShouldBe(2); // the rooms belong to the seeded manager
        (await CountAsync("inventory.showtime_seats")).ShouldBe(100 + 200 + 100);

        // The showtime that later tickets fight over: on sale, exactly 100 seats, all of them generated and available.
        (await CountAsync(
            "scheduling.showtimes s",
            "s.status = 'OnSale' AND (SELECT count(*) FROM inventory.showtime_seats ss "
            + "WHERE ss.showtime_id = s.id AND ss.status = 'Available') = 100"))
            .ShouldBe(1);
    }

    [Fact]
    public async Task Seed_without_the_manager_account_fails_and_creates_nothing()
    {
        await using var api = CreateApi();
        _ = api.CreateClient();

        var failure = await Should.ThrowAsync<InvalidOperationException>(() =>
            api.Services.GetServices<IModuleSeeder>().OfType<SchedulingSeeder>().Single().SeedAsync(CancellationToken.None));

        failure.Message.ShouldContain("Identity seed");
        (await CountAsync("scheduling.movies")).ShouldBe(0);
    }

    [Fact]
    public async Task Migrations_create_the_scheduling_and_inventory_schemas_from_an_empty_database()
    {
        var database = $"scheduling_migration_{Guid.NewGuid():N}";
        var admin = new NpgsqlConnectionStringBuilder(Containers.PostgresConnectionString) { Pooling = false };
        await TestSql.ExecuteAsync(admin.ConnectionString, $"CREATE DATABASE {database}");
        var empty = new NpgsqlConnectionStringBuilder(admin.ConnectionString) { Database = database }.ConnectionString;

        try
        {
            await using (var app = new ApiFactory(empty, Containers.RedisConnectionString) { MigrateOnStartup = true })
            {
                _ = app.CreateClient(); // starting the host applies the migrations to the empty database
            }

            (await TestSql.ScalarAsync<long>(empty, "SELECT count(*) FROM scheduling.__ef_migrations_history WHERE migration_id LIKE '%_AddScheduling'")).ShouldBe(1);
            (await TestSql.ScalarAsync<long>(empty, "SELECT count(*) FROM inventory.__ef_migrations_history WHERE migration_id LIKE '%_AddInventory'")).ShouldBe(1);
            (await TestSql.ScalarAsync<long>(empty, "SELECT count(*) FROM information_schema.tables WHERE table_schema = 'scheduling' AND table_name IN ('movies', 'rooms', 'room_seats', 'showtimes', 'ticket_prices')")).ShouldBe(5);
            (await TestSql.ScalarAsync<long>(empty, "SELECT count(*) FROM information_schema.tables WHERE table_schema = 'inventory' AND table_name = 'showtime_seats'")).ShouldBe(1);

            // btree_gist comes from the migration, and so does the exclusion constraint that needs it (BR-20).
            (await TestSql.ScalarAsync<bool>(empty, "SELECT EXISTS (SELECT 1 FROM pg_extension WHERE extname = 'btree_gist')")).ShouldBeTrue();
            (await TestSql.ScalarAsync<long>(empty, "SELECT count(*) FROM pg_constraint WHERE conname = 'ex_showtimes_room_no_overlap' AND contype = 'x'")).ShouldBe(1);
        }
        finally
        {
            await TestSql.ExecuteAsync(admin.ConnectionString, $"DROP DATABASE IF EXISTS {database} WITH (FORCE)");
        }
    }

    /// <summary>The constraint on its own, with plain SQL: it refuses an overlap without any help from the application.</summary>
    [Fact]
    public async Task The_database_refuses_overlapping_showtimes_with_a_buffer_of_15_minutes()
    {
        await using var api = CreateApi();
        _ = api.CreateClient();
        var movie = Guid.CreateVersion7();
        var room = Guid.CreateVersion7();
        var owner = Guid.CreateVersion7();
        var start = new DateTimeOffset(2030, 1, 1, 18, 0, 0, TimeSpan.Zero);
        await TestSql.ExecuteAsync(
            Containers.PostgresConnectionString,
            "INSERT INTO scheduling.movies (id, title, duration_minutes, created_at) VALUES (@movie, 'm', 100, now()); "
            + "INSERT INTO scheduling.rooms (id, owner_id, name, created_at) VALUES (@room, @owner, 'r', now())",
            ("movie", movie),
            ("room", room),
            ("owner", owner));

        Task Insert(DateTimeOffset startsAt, string status = "NotOnSale") => TestSql.ExecuteAsync(
            Containers.PostgresConnectionString,
            "INSERT INTO scheduling.showtimes (id, movie_id, room_id, owner_id, starts_at, ends_at, status, created_at, cancelled_at) "
            + "VALUES (@id, @movie, @room, @owner, @start, @end, @status, now(), CASE WHEN @status = 'Cancelled' THEN now() END)",
            ("id", Guid.CreateVersion7()),
            ("movie", movie),
            ("room", room),
            ("owner", owner),
            ("start", startsAt),
            ("end", startsAt.AddMinutes(100)),
            ("status", status));

        await Insert(start); // 18:00 to 19:40, busy until 19:55

        foreach (var overlapping in new[] { start, start.AddMinutes(99), start.AddMinutes(114) })
        {
            var failure = await Should.ThrowAsync<PostgresException>(() => Insert(overlapping));
            failure.SqlState.ShouldBe(PostgresErrorCodes.ExclusionViolation);
            failure.ConstraintName.ShouldBe("ex_showtimes_room_no_overlap");
        }

        await Insert(start.AddMinutes(115)); // exactly when the buffer ends: allowed
        await Insert(start, status: "Cancelled"); // a cancelled showtime does not hold the room
    }
}
