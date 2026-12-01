namespace TicketSystem.Testing.Auth;

/// <summary>
/// Issues access tokens for tests (B16). The token never carries the role: the role is registered in the
/// <see cref="FakeUserRoleProvider"/> of the same host, the way the real Identity module will answer it.
/// </summary>
public sealed class TestTokens(FakeUserRoleProvider roles)
{
    /// <summary>Registers a new user with <paramref name="role"/> and returns a valid token for that user.</summary>
    public string For(string role) => For(role, Guid.CreateVersion7());

    /// <summary>Registers <paramref name="userId"/> with <paramref name="role"/> and returns a valid token for it.</summary>
    public string For(string role, Guid userId)
    {
        roles.SetRole(userId, role);
        return TestJwt.Create(userId);
    }
}
