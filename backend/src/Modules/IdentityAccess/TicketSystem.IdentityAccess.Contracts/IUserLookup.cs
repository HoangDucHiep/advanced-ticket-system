namespace TicketSystem.IdentityAccess.Contracts;

/// <summary>Finds a user's id by email. Lets another module's seed command address a seeded account (R8).</summary>
public interface IUserLookup
{
    /// <summary>Returns the id of the user with this email, or <c>null</c> when there is none.</summary>
    Task<Guid?> FindIdByEmailAsync(string email, CancellationToken ct);
}
