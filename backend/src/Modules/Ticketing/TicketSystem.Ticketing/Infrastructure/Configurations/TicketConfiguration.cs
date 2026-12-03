using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using TicketSystem.Ticketing.Domain.Tickets;

namespace TicketSystem.Ticketing.Infrastructure.Configurations;

/// <summary>Maps <c>ticketing.tickets</c> (data-model, "Schema ticketing").</summary>
internal sealed class TicketConfiguration : IEntityTypeConfiguration<Ticket>
{
    public void Configure(EntityTypeBuilder<Ticket> ticket)
    {
        ticket.ToTable("tickets");
        ticket.HasKey(t => t.Id);
        ticket.Property(t => t.Id).ValueGeneratedNever();

        ticket.Property(t => t.BookingId).IsRequired();
        ticket.Property(t => t.CustomerId).IsRequired();
        ticket.Property(t => t.ShowtimeId).IsRequired();
        ticket.Property(t => t.ShowtimeSeatId).IsRequired();
        ticket.Property(t => t.SeatLabel).IsRequired();
        ticket.Property(t => t.IssuedAt).IsRequired();

        // INV-01: one seat, one ticket. A repeated payment event that slipped through every other guard still dies here.
        ticket.HasIndex(t => t.ShowtimeSeatId).IsUnique();

        // "My tickets", newest first (FR-17), and "the tickets of one booking".
        ticket.HasIndex(t => new { t.CustomerId, t.IssuedAt }).IsDescending(false, true);
        ticket.HasIndex(t => t.BookingId);
    }
}
