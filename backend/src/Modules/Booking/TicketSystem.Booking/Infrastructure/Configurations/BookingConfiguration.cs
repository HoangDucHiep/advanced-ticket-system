using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using TicketSystem.Booking.Domain.Bookings;

using BookingAggregate = TicketSystem.Booking.Domain.Bookings.Booking;

namespace TicketSystem.Booking.Infrastructure.Configurations;

/// <summary>
/// Maps <c>booking.bookings</c>, <c>booking.booking_lines</c> and <c>booking.booking_history</c> (data-model,
/// "Schema booking"). The checks and indexes EF can express are here; the <c>REVOKE</c> that makes the history
/// append-only is written by hand in the migration.
/// </summary>
internal sealed class BookingConfiguration : IEntityTypeConfiguration<BookingAggregate>
{
    public void Configure(EntityTypeBuilder<BookingAggregate> booking)
    {
        booking.ToTable("bookings", table =>
        {
            table.HasCheckConstraint(
                "ck_bookings_status",
                $"status IN ({string.Join(", ", Enum.GetNames<BookingStatus>().Select(name => $"'{name}'"))})");
            table.HasCheckConstraint(
                "ck_bookings_cancel_reason_matches_status", "(status = 'Cancelled') = (cancel_reason IS NOT NULL)");
            table.HasCheckConstraint(
                "ck_bookings_cancel_reason",
                $"cancel_reason IN ({string.Join(", ", Enum.GetNames<BookingCancelReason>().Select(name => $"'{name}'"))})");
            table.HasCheckConstraint(
                "ck_bookings_closed_at_matches_status", "(status = 'AwaitingPayment') = (closed_at IS NULL)");
            table.HasCheckConstraint("ck_bookings_total_amount", "total_amount >= 0");
        });
        booking.HasKey(b => b.Id);
        booking.Property(b => b.Id).ValueGeneratedNever();

        booking.Property(b => b.CustomerId).IsRequired();
        booking.Property(b => b.ShowtimeId).IsRequired();
        booking.Property(b => b.Status).IsRequired();
        booking.Property(b => b.ExpiresAt).IsRequired();
        booking.Property(b => b.TotalAmount).IsRequired();
        booking.Property(b => b.CreatedAt).IsRequired();

        // Only bookings that still wait are in the index, so the expiry worker's scan stays small (FR-04).
        booking.HasIndex(b => b.ExpiresAt).HasFilter("status = 'AwaitingPayment'");
        booking.HasIndex(b => new { b.CustomerId, b.ShowtimeId });
        booking.HasIndex(b => new { b.CustomerId, b.CreatedAt }).IsDescending(false, true);
        booking.HasIndex(b => new { b.ShowtimeId, b.Status });

        booking.OwnsMany(b => b.Lines, line =>
        {
            line.ToTable("booking_lines", table =>
            {
                table.HasCheckConstraint(
                    "ck_booking_lines_seat_weight",
                    "seat_weight = CASE seat_type WHEN 'Couple' THEN 2 ELSE 1 END");
                table.HasCheckConstraint("ck_booking_lines_price", "price >= 0");
            });
            line.WithOwner().HasForeignKey("BookingId");
            line.HasKey("BookingId", nameof(BookingLine.ShowtimeSeatId));
        });

        booking.OwnsMany(b => b.History, entry =>
        {
            entry.ToTable("booking_history");
            entry.WithOwner().HasForeignKey("BookingId");
            entry.HasKey(e => e.Id);
            entry.Property(e => e.Id).ValueGeneratedOnAdd();
            entry.HasIndex("BookingId", nameof(BookingHistoryEntry.Id));
        });
    }
}
