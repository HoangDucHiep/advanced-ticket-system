using System.Security.Claims;
using System.Text;

using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

using TicketSystem.IdentityAccess.Application.Abstractions;
using TicketSystem.IdentityAccess.Domain.Users;
using TicketSystem.Shared.Infrastructure.Web;

namespace TicketSystem.IdentityAccess.Infrastructure.Security;

/// <summary>
/// Signs HS256 access tokens with the same <see cref="JwtOptions"/> (issuer, audience, key) that the host's
/// authentication validates them with. The token says who the caller is (<c>sub</c>) and nothing about the role.
/// </summary>
internal sealed class JwtAccessTokenIssuer(IOptions<JwtOptions> options, TimeProvider time) : IAccessTokenIssuer
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(15);

    public AccessToken Issue(UserId userId)
    {
        var jwt = options.Value;
        var now = time.GetUtcNow();
        var expires = now + Lifetime;

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            Subject = new ClaimsIdentity([
                new Claim(JwtRegisteredClaimNames.Sub, userId.Value.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.CreateVersion7().ToString()),
            ]),
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expires.UtcDateTime,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
                SecurityAlgorithms.HmacSha256),
        };

        return new AccessToken(new JsonWebTokenHandler().CreateToken(descriptor), expires);
    }
}
