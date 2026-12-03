using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using TicketSystem.Scheduling.Domain.Rooms;

namespace TicketSystem.Scheduling.Infrastructure.Configurations;

/// <summary>Maps <c>scheduling.rooms</c> and <c>scheduling.room_seats</c> (data-model, "Schema scheduling").</summary>
internal sealed class RoomConfiguration : IEntityTypeConfiguration<Room>, IEntityTypeConfiguration<RoomSeat>
{
    /// <summary>
    /// Name of the unique index on <c>(owner_id, name)</c>. The repository recognizes a duplicate name by it, so it
    /// is a constant shared by the mapping and the repository (C-14).
    /// </summary>
    public const string OwnerNameUniqueIndex = "ux_rooms_owner_id_name";

    public void Configure(EntityTypeBuilder<Room> room)
    {
        room.ToTable("rooms");
        room.HasKey(r => r.Id);
        room.Property(r => r.Id).ValueGeneratedNever();

        room.Property(r => r.OwnerId).IsRequired(); // identity.users.id: another schema, so no foreign key
        room.Property(r => r.Name).IsRequired();
        room.Property(r => r.CreatedAt).IsRequired();
        room.HasIndex(r => new { r.OwnerId, r.Name }).IsUnique().HasDatabaseName(OwnerNameUniqueIndex);

        room.HasMany(r => r.Seats).WithOne().HasForeignKey(seat => seat.RoomId).OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<RoomSeat> seat)
    {
        seat.ToTable("room_seats", table =>
        {
            table.HasCheckConstraint("ck_room_seats_seat_number", "seat_number > 0");
            table.HasCheckConstraint(
                "ck_room_seats_seat_type",
                $"seat_type IN ({string.Join(", ", Enum.GetNames<SeatType>().Select(name => $"'{name}'"))})");
        });
        seat.HasKey(s => s.Id);
        seat.Property(s => s.Id).ValueGeneratedNever();

        seat.Property(s => s.RowLabel).IsRequired();
        seat.Property(s => s.SeatNumber).IsRequired();
        seat.Property(s => s.SeatType).IsRequired();
        seat.HasIndex(s => new { s.RoomId, s.RowLabel, s.SeatNumber }).IsUnique();
    }
}
