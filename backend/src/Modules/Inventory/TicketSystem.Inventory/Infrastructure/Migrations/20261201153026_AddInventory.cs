using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TicketSystem.Inventory.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddInventory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "inventory");

            migrationBuilder.CreateTable(
                name: "showtime_seats",
                schema: "inventory",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    showtime_id = table.Column<Guid>(type: "uuid", nullable: false),
                    room_seat_id = table.Column<Guid>(type: "uuid", nullable: false),
                    row_label = table.Column<string>(type: "text", nullable: false),
                    seat_number = table.Column<int>(type: "integer", nullable: false),
                    seat_type = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false, defaultValue: "Available"),
                    hold_id = table.Column<Guid>(type: "uuid", nullable: true),
                    held_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 0L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_showtime_seats", x => x.id);
                    table.CheckConstraint("ck_showtime_seats_hold", "(status = 'Held' AND hold_id IS NOT NULL AND held_until IS NOT NULL) OR (status <> 'Held' AND hold_id IS NULL AND held_until IS NULL)");
                    table.CheckConstraint("ck_showtime_seats_seat_type", "seat_type IN ('Standard', 'Couple', 'VIP')");
                    table.CheckConstraint("ck_showtime_seats_status", "status IN ('Available', 'Held', 'Sold', 'Blocked')");
                });

            migrationBuilder.CreateIndex(
                name: "ix_showtime_seats_hold_id",
                schema: "inventory",
                table: "showtime_seats",
                column: "hold_id",
                filter: "hold_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_showtime_seats_showtime_id_room_seat_id",
                schema: "inventory",
                table: "showtime_seats",
                columns: new[] { "showtime_id", "room_seat_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "showtime_seats",
                schema: "inventory");
        }
    }
}
