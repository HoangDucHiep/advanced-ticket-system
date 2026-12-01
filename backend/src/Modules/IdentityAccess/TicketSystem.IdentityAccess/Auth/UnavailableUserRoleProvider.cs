using TicketSystem.IdentityAccess.Contracts;

namespace TicketSystem.IdentityAccess.Auth;

/// <summary>
/// Placeholder until Identity (M1-01) provides the real <see cref="IUserRoleProvider"/>. It fails closed:
/// nobody has a role, so every role policy answers 403.
/// </summary>
internal sealed class UnavailableUserRoleProvider : IUserRoleProvider
{
    public Task<string?> GetCurrentRoleAsync(Guid userId, CancellationToken ct) => Task.FromResult<string?>(null);
}
