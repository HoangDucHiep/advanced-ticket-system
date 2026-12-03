using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using TicketSystem.Inventory.Domain.ShowtimeSeats;

namespace TicketSystem.Inventory.Infrastructure.Configurations;

/// <summary>Maps <c>inventory.showtime_seats</c> (data-model, "Schema inventory").</summary>
internal sealed class ShowtimeSeatConfiguration : IEntityTypeConfiguration<ShowtimeSeat>
{
    public void Configure(EntityTypeBuilder<ShowtimeSeat> seat)
    {
        seat.ToTable("showtime_seats", table =>
        {
            table.HasCheckConstraint(
                "ck_showtime_seats_status",
                $"status IN ({string.Join(", ", Enum.GetNames<SeatStatus>().Select(name => $"'{name}'"))})");
            table.HasCheckConstraint(
                "ck_showtime_seats_hold",
                "(status = 'Held' AND hold_id IS NOT NULL AND held_until IS NOT NULL) "
                + "OR (status <> 'Held' AND hold_id IS NULL AND held_until IS NULL)");
            table.HasCheckConstraint("ck_showtime_seats_seat_type", "seat_type IN ('Standard', 'Couple', 'VIP')");
        });
        seat.HasKey(s => s.Id);
        seat.Property(s => s.Id).ValueGeneratedNever();

        seat.Property(s => s.ShowtimeId).IsRequired();
        seat.Property(s => s.RoomSeatId).IsRequired();
        seat.Property(s => s.RowLabel).IsRequired();
        seat.Property(s => s.SeatNumber).IsRequired();
        seat.Property(s => s.SeatType).IsRequired();
        seat.Property(s => s.Status).IsRequired().HasDefaultValue(SeatStatus.Available);
        seat.Property(s => s.Version).HasDefaultValue(0L);

        // One room seat generates exactly one showtime seat (cut boundary #5); the prefix also serves "the seats of a showtime".
        seat.HasIndex(s => new { s.ShowtimeId, s.RoomSeatId }).IsUnique();

        // Only held seats are in the index, so it stays small although the table is the largest of the system.
        seat.HasIndex(s => s.HoldId).HasFilter("hold_id IS NOT NULL");
    }
}
