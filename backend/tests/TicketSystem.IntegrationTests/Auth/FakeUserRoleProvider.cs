using System.Collections.Concurrent;

using TicketSystem.IdentityAccess.Contracts;

namespace TicketSystem.IntegrationTests.Auth;

/// <summary>
/// Test double for the role contract. The real one arrives with the Identity module (M1-01). Tests change a
/// user's role between two requests to prove the role is read per request, never kept in the token.
/// </summary>
public sealed class FakeUserRoleProvider : IUserRoleProvider
{
    private readonly ConcurrentDictionary<Guid, string> _roles = new();

    public void SetRole(Guid userId, string role) => _roles[userId] = role;

    public Task<string?> GetCurrentRoleAsync(Guid userId, CancellationToken ct) =>
        Task.FromResult(_roles.TryGetValue(userId, out var role) ? role : null);
}
