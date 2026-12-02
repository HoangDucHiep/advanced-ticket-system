using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using TicketSystem.IdentityAccess.Domain.Users;

namespace TicketSystem.IdentityAccess.Infrastructure.Configurations;

/// <summary>Maps <c>identity.role_changes</c>, the append-only role history (INV-03).</summary>
internal sealed class RoleChangeConfiguration : IEntityTypeConfiguration<RoleChange>
{
    public void Configure(EntityTypeBuilder<RoleChange> change)
    {
        change.ToTable("role_changes");
        change.HasKey(c => c.Id);
        change.Property(c => c.Id).ValueGeneratedOnAdd();

        change.HasOne<User>().WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Restrict);
        change.HasIndex(c => new { c.UserId, c.Id });
    }
}
