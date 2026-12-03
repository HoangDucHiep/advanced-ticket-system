using TicketSystem.Shared.Abstractions.Application;

namespace TicketSystem.IdentityAccess.Application.Users;

/// <summary>Checks an email and password and issues an access token.</summary>
public sealed record LoginCommand(string Email, string Password) : ICommand<LoginResponse>;

/// <summary>The token a successful login returns. The refresh token arrives with M2-03.</summary>
public sealed record LoginResponse(string AccessToken, DateTimeOffset AccessTokenExpiresAt);
