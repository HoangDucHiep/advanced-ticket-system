namespace TicketSystem.IdentityAccess.Application.Abstractions;

/// <summary>Hashes and checks passwords.</summary>
internal interface ICredentialHasher
{
    /// <summary>Returns a salted hash of <paramref name="password"/>.</summary>
    string Hash(string password);

    /// <summary>
    /// Returns whether <paramref name="password"/> matches <paramref name="passwordHash"/>. A <c>null</c> hash (no such
    /// user) is checked against a fixed dummy hash and always fails, so an unknown email costs as much time as a wrong password.
    /// </summary>
    bool Verify(string? passwordHash, string password);
}
