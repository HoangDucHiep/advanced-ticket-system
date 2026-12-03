using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace TicketSystem.Booking.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddBooking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "booking");

            migrationBuilder.CreateTable(
                name: "bookings",
                schema: "booking",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    showtime_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    total_amount = table.Column<long>(type: "bigint", nullable: false),
                    cancel_reason = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    closed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bookings", x => x.id);
                    table.CheckConstraint("ck_bookings_cancel_reason", "cancel_reason IN ('Customer', 'ShowtimeCancelled')");
                    table.CheckConstraint("ck_bookings_cancel_reason_matches_status", "(status = 'Cancelled') = (cancel_reason IS NOT NULL)");
                    table.CheckConstraint("ck_bookings_closed_at_matches_status", "(status = 'AwaitingPayment') = (closed_at IS NULL)");
                    table.CheckConstraint("ck_bookings_status", "status IN ('AwaitingPayment', 'Paid', 'Expired', 'Cancelled')");
                    table.CheckConstraint("ck_bookings_total_amount", "total_amount >= 0");
                });

            migrationBuilder.CreateTable(
                name: "booking_history",
                schema: "booking",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    from_status = table.Column<string>(type: "text", nullable: true),
                    to_status = table.Column<string>(type: "text", nullable: false),
                    reason = table.Column<string>(type: "text", nullable: true),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    booking_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_booking_history", x => x.id);
                    table.ForeignKey(
                        name: "fk_booking_history_bookings_booking_id",
                        column: x => x.booking_id,
                        principalSchema: "booking",
                        principalTable: "bookings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Hand-written (INV-07, append-only history): the migration role, which is also the application role,
            // may only insert and read booking_history. This guards against a stray UPDATE or DELETE from the
            // application. It is not a hard guarantee: a table owner or superuser can re-grant, so a real guarantee
            // needs separate migration and application roles (not done here). Respawn in tests runs as the container
            // superuser, which ignores this REVOKE.
            migrationBuilder.Sql("REVOKE UPDATE, DELETE ON booking.booking_history FROM CURRENT_USER;");

            migrationBuilder.CreateTable(
                name: "booking_lines",
                schema: "booking",
                columns: table => new
                {
                    showtime_seat_id = table.Column<Guid>(type: "uuid", nullable: false),
                    booking_id = table.Column<Guid>(type: "uuid", nullable: false),
                    seat_label = table.Column<string>(type: "text", nullable: false),
                    seat_type = table.Column<string>(type: "text", nullable: false),
                    seat_weight = table.Column<short>(type: "smallint", nullable: false),
                    price = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_booking_lines", x => new { x.booking_id, x.showtime_seat_id });
                    table.CheckConstraint("ck_booking_lines_price", "price >= 0");
                    table.CheckConstraint("ck_booking_lines_seat_weight", "seat_weight = CASE seat_type WHEN 'Couple' THEN 2 ELSE 1 END");
                    table.ForeignKey(
                        name: "fk_booking_lines_bookings_booking_id",
                        column: x => x.booking_id,
                        principalSchema: "booking",
                        principalTable: "bookings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_booking_history_booking_id_id",
                schema: "booking",
                table: "booking_history",
                columns: new[] { "booking_id", "id" });

            migrationBuilder.CreateIndex(
                name: "ix_bookings_customer_id_created_at",
                schema: "booking",
                table: "bookings",
                columns: new[] { "customer_id", "created_at" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "ix_bookings_customer_id_showtime_id",
                schema: "booking",
                table: "bookings",
                columns: new[] { "customer_id", "showtime_id" });

            migrationBuilder.CreateIndex(
                name: "ix_bookings_expires_at",
                schema: "booking",
                table: "bookings",
                column: "expires_at",
                filter: "status = 'AwaitingPayment'");

            migrationBuilder.CreateIndex(
                name: "ix_bookings_showtime_id_status",
                schema: "booking",
                table: "bookings",
                columns: new[] { "showtime_id", "status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "booking_history",
                schema: "booking");

            migrationBuilder.DropTable(
                name: "booking_lines",
                schema: "booking");

            migrationBuilder.DropTable(
                name: "bookings",
                schema: "booking");
        }
    }
}
