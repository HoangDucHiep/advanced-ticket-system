namespace TicketSystem.Shared.Abstractions.Application;

/// <summary>
/// The caller of the current request. Implemented by the auth foundation (M0-06); the role comes from
/// the role contract, never from a JWT claim.
/// </summary>
public interface ICurrentUser
{
    /// <summary>Gets whether the request carries a valid identity.</summary>
    bool IsAuthenticated { get; }

    /// <summary>Gets the caller's user id, or <c>null</c> when anonymous.</summary>
    Guid? UserId { get; }

    /// <summary>
    /// Returns the caller's current role, or <c>null</c> when anonymous or when the user no longer exists.
    /// Asynchronous because the role is read from the store, not from the token.
    /// </summary>
    Task<string?> GetRoleAsync(CancellationToken ct);
}
