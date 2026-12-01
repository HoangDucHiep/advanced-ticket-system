namespace TicketSystem.IdentityAccess.Contracts;

/// <summary>
/// Answers which role a user has right now. The role is never read from the token, so a revoked role stops
/// working on the next request (BR-26).
/// </summary>
public interface IUserRoleProvider
{
    /// <summary>Returns the user's current role, or <c>null</c> when the user does not exist.</summary>
    Task<string?> GetCurrentRoleAsync(Guid userId, CancellationToken ct);
}
