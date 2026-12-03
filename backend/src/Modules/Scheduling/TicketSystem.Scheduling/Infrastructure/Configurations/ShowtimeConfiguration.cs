using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using TicketSystem.Scheduling.Domain.Movies;
using TicketSystem.Scheduling.Domain.Rooms;
using TicketSystem.Scheduling.Domain.Showtimes;

namespace TicketSystem.Scheduling.Infrastructure.Configurations;

/// <summary>Maps <c>scheduling.showtimes</c> and <c>scheduling.ticket_prices</c> (data-model, "Schema scheduling").</summary>
internal sealed class ShowtimeConfiguration : IEntityTypeConfiguration<Showtime>
{
    /// <summary>
    /// Name of the exclusion constraint that keeps showtimes of one room apart. EF cannot express it, so the
    /// migration creates it by hand; the repository recognizes an overlap by this name.
    /// </summary>
    public const string RoomNoOverlapConstraint = "ex_showtimes_room_no_overlap";

    public void Configure(EntityTypeBuilder<Showtime> showtime)
    {
        showtime.ToTable("showtimes", table =>
        {
            table.HasCheckConstraint(
                "ck_showtimes_status",
                $"status IN ({string.Join(", ", Enum.GetNames<ShowtimeStatus>().Select(name => $"'{name}'"))})");
            table.HasCheckConstraint("ck_showtimes_ends_after_start", "ends_at > starts_at");
            table.HasCheckConstraint("ck_showtimes_cancelled_at", "(status = 'Cancelled') = (cancelled_at IS NOT NULL)");
        });
        showtime.HasKey(s => s.Id);
        showtime.Property(s => s.Id).ValueGeneratedNever();

        showtime.Property(s => s.OwnerId).IsRequired(); // = rooms.owner_id when the showtime was created
        showtime.Property(s => s.StartsAt).IsRequired();
        showtime.Property(s => s.EndsAt).IsRequired();
        showtime.Property(s => s.Status).IsRequired();
        showtime.Property(s => s.CreatedAt).IsRequired();

        showtime.HasOne<Movie>().WithMany().HasForeignKey(s => s.MovieId).OnDelete(DeleteBehavior.Restrict);
        showtime.HasOne<Room>().WithMany().HasForeignKey(s => s.RoomId).OnDelete(DeleteBehavior.Restrict);

        showtime.HasIndex(s => new { s.Status, s.StartsAt }).HasFilter("status = 'OnSale'");
        showtime.HasIndex(s => new { s.MovieId, s.StartsAt });
        showtime.HasIndex(s => new { s.OwnerId, s.StartsAt });

        showtime.OwnsMany(s => s.Prices, price =>
        {
            price.ToTable("ticket_prices", table =>
            {
                table.HasCheckConstraint("ck_ticket_prices_amount", "amount >= 0");
                table.HasCheckConstraint(
                    "ck_ticket_prices_seat_type",
                    $"seat_type IN ({string.Join(", ", Enum.GetNames<SeatType>().Select(name => $"'{name}'"))})");
            });
            price.WithOwner().HasForeignKey("ShowtimeId");
            price.HasKey("ShowtimeId", nameof(TicketPrice.SeatType));
        });
    }
}
