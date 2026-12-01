using System.Security.Claims;
using System.Text;

using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace TicketSystem.IntegrationTests.Auth;

/// <summary>
/// Signs access tokens for tests, standing in for the Identity module that will issue them (M1-01).
/// M0-08 moves this into the shared <c>TicketSystem.Testing</c> project.
/// </summary>
public static class TestJwt
{
    public const string Issuer = "test-issuer";
    public const string Audience = "test-audience";

    // 64 characters: long enough for HS256 and for the HS512 case in the tests.
    public const string SigningKey = "test-signing-key-test-signing-key-test-signing-key-0123456789abc";

    public static string Create(
        Guid userId,
        string? roleClaim = null,
        TimeSpan? lifetime = null,
        string issuer = Issuer,
        string audience = Audience,
        string signingKey = SigningKey,
        string algorithm = SecurityAlgorithms.HmacSha256)
    {
        var expires = DateTime.UtcNow + (lifetime ?? TimeSpan.FromMinutes(15));
        var claims = new List<Claim> { new("sub", userId.ToString()) };
        if (roleClaim is not null)
        {
            claims.Add(new Claim("role", roleClaim));
        }

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            Subject = new ClaimsIdentity(claims),
            NotBefore = expires.AddMinutes(-30),
            Expires = expires,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
                algorithm),
        };

        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}
