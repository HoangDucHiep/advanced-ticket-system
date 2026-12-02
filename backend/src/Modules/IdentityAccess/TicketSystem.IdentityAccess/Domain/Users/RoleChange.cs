namespace TicketSystem.IdentityAccess.Domain.Users;

/// <summary>
/// One row of the append-only role history. Only the table exists in M1-01; role changes arrive with.
/// A plain class, not an <c>Entity</c>: its key is a database-generated <c>bigint</c>, not a typed id.
/// </summary>
internal sealed class RoleChange
{
    /// <summary>Gets the insertion-ordered key.</summary>
    public long Id { get; private set; }

    /// <summary>Gets the user whose role changed.</summary>
    public UserId UserId { get; private set; }

    /// <summary>Gets the role before the change.</summary>
    public Role FromRole { get; private set; }

    /// <summary>Gets the role after the change.</summary>
    public Role ToRole { get; private set; }

    /// <summary>Gets who made the change.</summary>
    public UserId ChangedBy { get; private set; }

    /// <summary>Gets when the role changed.</summary>
    public DateTimeOffset ChangedAt { get; private set; }
}
