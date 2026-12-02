using TicketSystem.IdentityAccess.Domain.Users;

namespace TicketSystem.IdentityAccess.Application.Abstractions;

/// <summary>Issues access tokens that the JWT authentication of the host accepts.</summary>
internal interface IAccessTokenIssuer
{
    /// <summary>Issues a token that names <paramref name="userId"/> and nothing else: no role.</summary>
    AccessToken Issue(UserId userId);
}

/// <summary>A signed token and the moment it stops working.</summary>
internal sealed record AccessToken(string Value, DateTimeOffset ExpiresAt);
