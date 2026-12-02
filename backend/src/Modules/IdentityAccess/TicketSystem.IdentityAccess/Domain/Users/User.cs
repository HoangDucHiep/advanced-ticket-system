using TicketSystem.Shared.Abstractions.Domain;

namespace TicketSystem.IdentityAccess.Domain.Users;

/// <summary>Aggregate root: one person who can log in, with exactly one role.</summary>
internal sealed class User : AggregateRoot<UserId>
{
    private User(UserId id, Email email, string passwordHash, Role role, DateTimeOffset now)
        : base(id)
    {
        Email = email;
        PasswordHash = passwordHash;
        Role = role;
        RoleVersion = 1;
        CreatedAt = now;
    }

    /// <summary>Parameterless constructor for EF materialization only.</summary>
    private User()
    {
    }

    /// <summary>Gets the address, the login name.</summary>
    public Email Email { get; private set; } = null!;

    /// <summary>Gets the PBKDF2 hash of the password; the password itself is never stored.</summary>
    public string PasswordHash { get; private set; } = null!;

    /// <summary>Gets the current role.</summary>
    public Role Role { get; private set; }

    /// <summary>Gets the version of the role; it grows with every role change and versions the role cache.</summary>
    public int RoleVersion { get; private set; }

    /// <summary>Gets when the user was created.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Registers a new user. Self-registration is always a <see cref="Role.Customer"/>.</summary>
    public static User Register(Email email, string passwordHash, DateTimeOffset now) =>
        Provision(email, passwordHash, Role.Customer, now);

    /// <summary>
    /// Creates a user with a chosen role. Not reachable from HTTP registration; for accounts made by the
    /// seed command (and later by an administrator), which start at the right role with no role change to record.
    /// </summary>
    public static User Provision(Email email, string passwordHash, Role role, DateTimeOffset now)
    {
        var user = new User(EntityId.New<UserId>(), email, passwordHash, role, now);
        user.RaiseDomainEvent(new UserRegisteredDomainEvent(user.Id, email.Value, now));
        return user;
    }
}
