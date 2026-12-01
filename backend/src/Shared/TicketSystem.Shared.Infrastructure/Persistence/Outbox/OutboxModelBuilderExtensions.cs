using Microsoft.EntityFrameworkCore;

namespace TicketSystem.Shared.Infrastructure.Persistence.Outbox;

/// <summary>Opt-in mapping of the shared outbox table into a module schema.</summary>
public static class OutboxModelBuilderExtensions
{
    /// <summary>Maps outbox_messages in the default schema of the context.</summary>
    public static ModelBuilder AddOutbox(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OutboxMessage>(outbox =>
        {
            outbox.ToTable("outbox_messages");
            outbox.HasKey(m => m.Id);
            outbox.Property(m => m.Id).UseIdentityAlwaysColumn();
            outbox.Property(m => m.Payload).HasColumnType("jsonb");
            outbox.HasIndex(m => new { m.AvailableAt, m.Id })
                .HasFilter("processed_at IS NULL AND dead_at IS NULL");
        });
        return modelBuilder;
    }
}
