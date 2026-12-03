using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using TicketSystem.Payment.Domain.Events;

namespace TicketSystem.Payment.Infrastructure.Configurations;

/// <summary>
/// Maps <c>payment.payment_events</c> (data-model, "Schema payment"). The <c>REVOKE UPDATE, DELETE</c> that makes it
/// append-only is written by hand in the migration.
/// </summary>
internal sealed class PaymentEventConfiguration : IEntityTypeConfiguration<PaymentEvent>
{
    public void Configure(EntityTypeBuilder<PaymentEvent> paymentEvent)
    {
        paymentEvent.ToTable("payment_events");
        paymentEvent.HasKey(e => e.Id);
        paymentEvent.Property(e => e.Id).ValueGeneratedOnAdd();

        paymentEvent.Property(e => e.StripeEventId).IsRequired();
        paymentEvent.Property(e => e.Type).IsRequired();
        paymentEvent.Property(e => e.Payload).IsRequired().HasColumnType("jsonb");
        paymentEvent.Property(e => e.ReceivedAt).IsRequired();

        // The mechanism that makes a notification run once (BR-17, concurrency.md #7).
        paymentEvent.HasIndex(e => e.StripeEventId).IsUnique();

        // The notifications of one intent, in arrival order (FR-31).
        paymentEvent.HasIndex(e => new { e.IntentId, e.Id });
    }
}
