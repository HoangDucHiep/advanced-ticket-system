using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TicketSystem.Scheduling.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddScheduling : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "scheduling");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:btree_gist", ",,");

            migrationBuilder.CreateTable(
                name: "movies",
                schema: "scheduling",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    title = table.Column<string>(type: "text", nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    duration_minutes = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_movies", x => x.id);
                    table.CheckConstraint("ck_movies_duration", "duration_minutes > 0");
                });

            migrationBuilder.CreateTable(
                name: "rooms",
                schema: "scheduling",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rooms", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "room_seats",
                schema: "scheduling",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    room_id = table.Column<Guid>(type: "uuid", nullable: false),
                    row_label = table.Column<string>(type: "text", nullable: false),
                    seat_number = table.Column<int>(type: "integer", nullable: false),
                    seat_type = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_room_seats", x => x.id);
                    table.CheckConstraint("ck_room_seats_seat_number", "seat_number > 0");
                    table.CheckConstraint("ck_room_seats_seat_type", "seat_type IN ('Standard', 'Couple', 'VIP')");
                    table.ForeignKey(
                        name: "fk_room_seats_rooms_room_id",
                        column: x => x.room_id,
                        principalSchema: "scheduling",
                        principalTable: "rooms",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "showtimes",
                schema: "scheduling",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    movie_id = table.Column<Guid>(type: "uuid", nullable: false),
                    room_id = table.Column<Guid>(type: "uuid", nullable: false),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false),
                    starts_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ends_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    cancelled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_showtimes", x => x.id);
                    table.CheckConstraint("ck_showtimes_cancelled_at", "(status = 'Cancelled') = (cancelled_at IS NOT NULL)");
                    table.CheckConstraint("ck_showtimes_ends_after_start", "ends_at > starts_at");
                    table.CheckConstraint("ck_showtimes_status", "status IN ('NotOnSale', 'OnSale', 'Cancelled')");
                    table.ForeignKey(
                        name: "fk_showtimes_movies_movie_id",
                        column: x => x.movie_id,
                        principalSchema: "scheduling",
                        principalTable: "movies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_showtimes_rooms_room_id",
                        column: x => x.room_id,
                        principalSchema: "scheduling",
                        principalTable: "rooms",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ticket_prices",
                schema: "scheduling",
                columns: table => new
                {
                    seat_type = table.Column<string>(type: "text", nullable: false),
                    showtime_id = table.Column<Guid>(type: "uuid", nullable: false),
                    amount = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ticket_prices", x => new { x.showtime_id, x.seat_type });
                    table.CheckConstraint("ck_ticket_prices_amount", "amount >= 0");
                    table.CheckConstraint("ck_ticket_prices_seat_type", "seat_type IN ('Standard', 'Couple', 'VIP')");
                    table.ForeignKey(
                        name: "fk_ticket_prices_showtimes_showtime_id",
                        column: x => x.showtime_id,
                        principalSchema: "scheduling",
                        principalTable: "showtimes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Hand-written (BR-20): EF cannot express an exclusion constraint. Two showtimes of one room may not overlap,
            // and the room stays busy for 15 minutes after a showtime ends (the cleaning buffer). The range is half-open,
            // so a showtime that starts exactly 15 minutes after the end of the previous one is allowed. A cancelled
            // showtime no longer holds the room. This is what stops two concurrent requests that both saw a free slot.
            // An index may only use IMMUTABLE functions, and timestamptz + interval is only STABLE (an interval can hold
            // days, whose length depends on the time zone). A fixed 15 minutes is immutable, so the sum lives in a function
            // that says so.
            migrationBuilder.Sql(
                "CREATE FUNCTION scheduling.showtime_busy_range(starts_at timestamptz, ends_at timestamptz) " +
                "RETURNS tstzrange LANGUAGE sql IMMUTABLE " +
                "AS $$ SELECT tstzrange(starts_at, ends_at + interval '15 minutes', '[)') $$;");

            migrationBuilder.Sql(
                "ALTER TABLE scheduling.showtimes ADD CONSTRAINT ex_showtimes_room_no_overlap " +
                "EXCLUDE USING gist (room_id WITH =, scheduling.showtime_busy_range(starts_at, ends_at) WITH &&) " +
                "WHERE (status <> 'Cancelled');");

            migrationBuilder.CreateIndex(
                name: "ix_room_seats_room_id_row_label_seat_number",
                schema: "scheduling",
                table: "room_seats",
                columns: new[] { "room_id", "row_label", "seat_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_rooms_owner_id_name",
                schema: "scheduling",
                table: "rooms",
                columns: new[] { "owner_id", "name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_showtimes_movie_id_starts_at",
                schema: "scheduling",
                table: "showtimes",
                columns: new[] { "movie_id", "starts_at" });

            migrationBuilder.CreateIndex(
                name: "ix_showtimes_owner_id_starts_at",
                schema: "scheduling",
                table: "showtimes",
                columns: new[] { "owner_id", "starts_at" });

            migrationBuilder.CreateIndex(
                name: "ix_showtimes_room_id",
                schema: "scheduling",
                table: "showtimes",
                column: "room_id");

            migrationBuilder.CreateIndex(
                name: "ix_showtimes_status_starts_at",
                schema: "scheduling",
                table: "showtimes",
                columns: new[] { "status", "starts_at" },
                filter: "status = 'OnSale'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "room_seats",
                schema: "scheduling");

            migrationBuilder.DropTable(
                name: "ticket_prices",
                schema: "scheduling");

            migrationBuilder.DropTable(
                name: "showtimes",
                schema: "scheduling");

            migrationBuilder.DropTable(
                name: "movies",
                schema: "scheduling");

            migrationBuilder.DropTable(
                name: "rooms",
                schema: "scheduling");

            migrationBuilder.Sql("DROP FUNCTION scheduling.showtime_busy_range(timestamptz, timestamptz);");
        }
    }
}
