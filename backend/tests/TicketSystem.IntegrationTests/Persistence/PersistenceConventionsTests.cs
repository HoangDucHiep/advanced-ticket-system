using Dapper;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Shouldly;

using TicketSystem.Shared.Abstractions.Domain;
using TicketSystem.Shared.Abstractions.Persistence;

namespace TicketSystem.IntegrationTests.Persistence;

public sealed class PersistenceConventionsTests(SampleDatabaseFixture database) : IClassFixture<SampleDatabaseFixture>
{
    private const string InsertOrder =
        "INSERT INTO sample.orders (id, status, placed_at, customer_name) VALUES (@Id, @Status, @PlacedAt, @CustomerName)";

    private static SampleOrder NewOrder(SampleOrderStatus status = SampleOrderStatus.Paid) => new()
    {
        Id = EntityId.New<SampleOrderId>(),
        Status = status,
        PlacedAt = new DateTimeOffset(2026, 11, 27, 9, 30, 0, TimeSpan.FromHours(7)),
        CustomerName = "An",
    };

    private async Task CommitAsync(SampleOrder order)
    {
        await using var scope = database.Services.CreateAsyncScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var context = scope.ServiceProvider.GetRequiredService<SampleDbContext>();
        await unitOfWork.BeginAsync();
        context.Orders.Add(order);
        await context.SaveChangesAsync();
        await unitOfWork.CommitAsync();
    }

    [Fact]
    public async Task Tables_and_columns_are_snake_case_in_schema()
    {
        (await database.ColumnsAsync("sample", "orders"))
            .ShouldBe(["id", "status", "placed_at", "customer_name"]);
    }

    [Fact]
    public async Task TypedId_roundtrips_via_EF()
    {
        var order = NewOrder();
        await CommitAsync(order);

        await using var scope = database.Services.CreateAsyncScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var context = scope.ServiceProvider.GetRequiredService<SampleDbContext>();
        await unitOfWork.BeginAsync();
        var loaded = await context.Orders.AsNoTracking().SingleAsync(o => o.Id == order.Id);
        loaded.Id.ShouldBe(order.Id);
    }

    [Fact]
    public async Task TypedId_roundtrips_via_Dapper()
    {
        var order = NewOrder();
        await using var scope = database.Services.CreateAsyncScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        await unitOfWork.BeginAsync();

        await unitOfWork.Connection.ExecuteAsync(
            InsertOrder,
            new { order.Id, Status = order.Status.ToString(), order.PlacedAt, order.CustomerName },
            unitOfWork.Transaction);
        var loaded = await unitOfWork.Connection.QuerySingleAsync<SampleOrder>(
            "SELECT id AS Id, placed_at AS PlacedAt, customer_name AS CustomerName FROM sample.orders WHERE id = @Id",
            new { order.Id },
            unitOfWork.Transaction);

        loaded.Id.ShouldBe(order.Id);
        loaded.PlacedAt.ShouldBe(order.PlacedAt.ToUniversalTime());
    }

    [Fact]
    public async Task Enum_is_stored_as_text()
    {
        var order = NewOrder(SampleOrderStatus.Paid);
        await CommitAsync(order);

        (await database.DataTypeAsync("sample", "orders", "status")).ShouldBe("text");
        (await database.ScalarAsync<string>("SELECT status FROM sample.orders WHERE id = @id", ("id", order.Id.Value)))
            .ShouldBe("Paid");
    }

    [Fact]
    public async Task DateTimeOffset_is_timestamptz()
    {
        (await database.DataTypeAsync("sample", "orders", "placed_at")).ShouldBe("timestamp with time zone");

        var order = NewOrder();
        await CommitAsync(order);

        await using var scope = database.Services.CreateAsyncScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var context = scope.ServiceProvider.GetRequiredService<SampleDbContext>();
        await unitOfWork.BeginAsync();
        var loaded = await context.Orders.AsNoTracking().SingleAsync(o => o.Id == order.Id);
        loaded.PlacedAt.UtcDateTime.ShouldBe(order.PlacedAt.UtcDateTime);
    }

    [Fact]
    public async Task Migrations_apply_on_empty_database()
    {
        (await database.ScalarAsync<long>("SELECT count(*) FROM sample.__ef_migrations_history")).ShouldBe(1);
        (await database.ScalarAsync<bool>(
            "SELECT EXISTS (SELECT 1 FROM information_schema.schemata WHERE schema_name = @s)", ("s", "sample")))
            .ShouldBeTrue();
    }

    [Fact]
    public async Task Btree_gist_is_created_by_migration()
    {
        (await database.ScalarAsync<bool>(
            "SELECT EXISTS (SELECT 1 FROM pg_extension WHERE extname = @e)", ("e", "btree_gist")))
            .ShouldBeTrue();
    }

    [Fact]
    public async Task Dapper_uses_unit_of_work_transaction()
    {
        var order = NewOrder();
        await using (var scope = database.Services.CreateAsyncScope())
        {
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            var context = scope.ServiceProvider.GetRequiredService<SampleDbContext>();
            await unitOfWork.BeginAsync();
            await unitOfWork.Connection.ExecuteAsync(
                InsertOrder,
                new { order.Id, Status = order.Status.ToString(), order.PlacedAt, order.CustomerName },
                unitOfWork.Transaction);

            // EF sees the uncommitted Dapper row, so both share one transaction.
            (await context.Orders.CountAsync(o => o.Id == order.Id)).ShouldBe(1);
            // No commit: disposing the scope rolls back.
        }

        (await database.ScalarAsync<long>("SELECT count(*) FROM sample.orders WHERE id = @id", ("id", order.Id.Value)))
            .ShouldBe(0);
    }

    [Fact]
    public async Task Outbox_table_has_the_shape_of_data_model()
    {
        (await database.ColumnsAsync("sample", "outbox_messages")).ShouldBe(
            ["id", "type", "payload", "available_at", "attempts", "locked_until", "last_error", "processed_at", "dead_at"]);
        (await database.DataTypeAsync("sample", "outbox_messages", "payload")).ShouldBe("jsonb");
        (await database.ScalarAsync<string>(
            "SELECT indexdef FROM pg_indexes WHERE schemaname = @s AND tablename = @t AND indexname LIKE @i",
            ("s", "sample"), ("t", "outbox_messages"), ("i", "ix_%")))
            .ShouldNotBeNull()
            .ShouldContain("WHERE ((processed_at IS NULL) AND (dead_at IS NULL))");
    }
}
