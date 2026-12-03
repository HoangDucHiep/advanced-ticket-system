using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using TicketSystem.Payment.Domain.Intents;

namespace TicketSystem.Payment.Infrastructure.Configurations;

/// <summary>Maps <c>payment.payment_intents</c> (data-model, "Schema payment"). Rows are written by hand-written SQL.</summary>
internal sealed class PaymentIntentConfiguration : IEntityTypeConfiguration<PaymentIntent>
{
    public void Configure(EntityTypeBuilder<PaymentIntent> intent)
    {
        intent.ToTable("payment_intents", table =>
        {
            table.HasCheckConstraint(
                "ck_payment_intents_status",
                $"status IN ({string.Join(", ", Enum.GetNames<PaymentIntentStatus>().Select(name => $"'{name}'"))})");
            table.HasCheckConstraint("ck_payment_intents_amount", "amount > 0");
            table.HasCheckConstraint("ck_payment_intents_currency", "currency = 'VND'");

            // "Collected" implies "has a time of collection": boolean <= is implication.
            table.HasCheckConstraint(
                "ck_payment_intents_captured_at",
                "(status IN ('Captured', 'RefundPending', 'Refunded')) <= (captured_at IS NOT NULL)");
        });
        intent.HasKey(i => i.Id);
        intent.Property(i => i.Id).ValueGeneratedNever();

        intent.Property(i => i.BookingId).IsRequired();
        intent.Property(i => i.Amount).IsRequired();
        intent.Property(i => i.Currency).IsRequired();
        intent.Property(i => i.Status).IsRequired();
        intent.Property(i => i.CreatedAt).IsRequired();

        // INV-05: one booking, one intent. ON CONFLICT (booking_id) is how a second "pay" returns the first intent.
        intent.HasIndex(i => i.BookingId).IsUnique();

        // A notification is matched by metadata.intent_id, but the Stripe id must still never repeat.
        intent.HasIndex(i => i.StripePaymentIntentId).IsUnique();
    }
}
