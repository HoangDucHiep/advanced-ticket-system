using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using TicketSystem.IdentityAccess.Domain.Users;

namespace TicketSystem.IdentityAccess.Infrastructure.Configurations;

/// <summary>Maps <c>identity.users</c> (data-model, "Schema identity").</summary>
internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    /// <summary>
    /// Name of the unique index on <c>email</c>. The repository recognizes a duplicate by this name, so it is
    /// a constant shared by the mapping and the repository (C-14).
    /// </summary>
    public const string EmailUniqueIndex = "ux_users_email";

    public void Configure(EntityTypeBuilder<User> user)
    {
        user.ToTable("users");
        user.HasKey(u => u.Id);
        user.Property(u => u.Id).ValueGeneratedNever();

        user.Property(u => u.Email)
            .HasConversion(email => email.Value, value => Email.FromDatabase(value))
            .IsRequired();
        user.HasIndex(u => u.Email).IsUnique().HasDatabaseName(EmailUniqueIndex);

        user.Property(u => u.PasswordHash).IsRequired();
        user.Property(u => u.Role).IsRequired();
        user.Property(u => u.RoleVersion).HasDefaultValue(1);
        user.Property(u => u.CreatedAt).IsRequired();

        // The domain lower-cases the email and never writes an unknown role; the database refuses anything else too.
        user.ToTable(table =>
        {
            table.HasCheckConstraint("ck_users_email_lowercase", "email = lower(email)");
            table.HasCheckConstraint(
                "ck_users_role",
                $"role IN ({string.Join(", ", Enum.GetNames<Role>().Select(name => $"'{name}'"))})");
        });
    }
}
