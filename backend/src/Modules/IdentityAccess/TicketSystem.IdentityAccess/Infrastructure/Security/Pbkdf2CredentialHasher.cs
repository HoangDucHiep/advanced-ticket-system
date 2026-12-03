using Microsoft.AspNetCore.Identity;

using TicketSystem.IdentityAccess.Application.Abstractions;

namespace TicketSystem.IdentityAccess.Infrastructure.Security;

/// <summary>PBKDF2 password hashing with the ASP.NET Core <see cref="PasswordHasher{TUser}"/> (data-model, <c>users.password_hash</c>).</summary>
internal sealed class Pbkdf2CredentialHasher : ICredentialHasher
{
    // PasswordHasher ignores the user argument; it is only part of the generic interface.
    private static readonly object NoUser = new();

    private readonly PasswordHasher<object> _hasher = new();
    private readonly string _dummyHash;

    public Pbkdf2CredentialHasher()
    {
        _dummyHash = _hasher.HashPassword(NoUser, "no-user-has-this-password");
    }

    public string Hash(string password) => _hasher.HashPassword(NoUser, password);

    public bool Verify(string? passwordHash, string password)
    {
        var result = _hasher.VerifyHashedPassword(NoUser, passwordHash ?? _dummyHash, password);
        return passwordHash is not null && result != PasswordVerificationResult.Failed;
    }
}
