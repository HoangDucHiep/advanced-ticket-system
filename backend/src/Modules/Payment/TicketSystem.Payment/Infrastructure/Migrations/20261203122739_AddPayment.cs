using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace TicketSystem.Payment.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPayment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "payment");

            migrationBuilder.CreateTable(
                name: "payment_events",
                schema: "payment",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    stripe_event_id = table.Column<string>(type: "text", nullable: false),
                    intent_id = table.Column<Guid>(type: "uuid", nullable: true),
                    type = table.Column<string>(type: "text", nullable: false),
                    amount = table.Column<long>(type: "bigint", nullable: true),
                    payload = table.Column<string>(type: "jsonb", nullable: false),
                    received_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payment_events", x => x.id);
                });

            // Hand-written (append-only record of notifications, FR-31): the migration role, which is also the application
            // role, may only insert and read payment_events. This guards against a stray UPDATE or DELETE from the
            // application. It is not a hard guarantee: a table owner or superuser can re-grant, so a real guarantee needs
            // separate migration and application roles (not done here). Respawn in tests runs as the container superuser,
            // which ignores this REVOKE.
            migrationBuilder.Sql("REVOKE UPDATE, DELETE ON payment.payment_events FROM CURRENT_USER;");

            migrationBuilder.CreateTable(
                name: "payment_intents",
                schema: "payment",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    booking_id = table.Column<Guid>(type: "uuid", nullable: false),
                    amount = table.Column<long>(type: "bigint", nullable: false),
                    currency = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    stripe_payment_intent_id = table.Column<string>(type: "text", nullable: true),
                    stripe_client_secret = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    captured_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payment_intents", x => x.id);
                    table.CheckConstraint("ck_payment_intents_amount", "amount > 0");
                    table.CheckConstraint("ck_payment_intents_captured_at", "(status IN ('Captured', 'RefundPending', 'Refunded')) <= (captured_at IS NOT NULL)");
                    table.CheckConstraint("ck_payment_intents_currency", "currency = 'VND'");
                    table.CheckConstraint("ck_payment_intents_status", "status IN ('Unpaid', 'Closed', 'Captured', 'RefundPending', 'Refunded')");
                });

            migrationBuilder.CreateIndex(
                name: "ix_payment_events_intent_id_id",
                schema: "payment",
                table: "payment_events",
                columns: new[] { "intent_id", "id" });

            migrationBuilder.CreateIndex(
                name: "ix_payment_events_stripe_event_id",
                schema: "payment",
                table: "payment_events",
                column: "stripe_event_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_payment_intents_booking_id",
                schema: "payment",
                table: "payment_intents",
                column: "booking_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_payment_intents_stripe_payment_intent_id",
                schema: "payment",
                table: "payment_intents",
                column: "stripe_payment_intent_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "payment_events",
                schema: "payment");

            migrationBuilder.DropTable(
                name: "payment_intents",
                schema: "payment");
        }
    }
}
