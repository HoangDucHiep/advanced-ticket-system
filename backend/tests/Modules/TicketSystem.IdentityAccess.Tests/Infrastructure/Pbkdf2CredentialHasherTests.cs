using TicketSystem.IdentityAccess.Infrastructure.Security;

namespace TicketSystem.IdentityAccess.Tests.Infrastructure;

/// <summary>The password hasher (C-22, C-23): salted PBKDF2, and an unknown user fails like a wrong password.</summary>
public sealed class Pbkdf2CredentialHasherTests
{
    private readonly Pbkdf2CredentialHasher _hasher = new();

    [Fact]
    public void Hash_is_salted_and_never_the_password()
    {
        var first = _hasher.Hash("correct-horse-battery");
        var second = _hasher.Hash("correct-horse-battery");

        first.ShouldNotContain("correct-horse-battery");
        first.ShouldNotBe(second);
    }

    [Fact]
    public void Verify_accepts_the_password_and_rejects_another()
    {
        var hash = _hasher.Hash("correct-horse-battery");

        _hasher.Verify(hash, "correct-horse-battery").ShouldBeTrue();
        _hasher.Verify(hash, "wrong-horse-battery").ShouldBeFalse();
    }

    [Fact]
    public void Verify_without_a_hash_fails_for_any_password() =>
        _hasher.Verify(passwordHash: null, "no-user-has-this-password").ShouldBeFalse();
}
