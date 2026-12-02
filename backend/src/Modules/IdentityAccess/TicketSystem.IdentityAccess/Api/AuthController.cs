using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using TicketSystem.IdentityAccess.Api.Requests;
using TicketSystem.IdentityAccess.Application;
using TicketSystem.IdentityAccess.Application.GetCurrentUser;
using TicketSystem.IdentityAccess.Application.Login;
using TicketSystem.IdentityAccess.Application.Register;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Infrastructure.Web;

namespace TicketSystem.IdentityAccess.Api;

/// <summary>Register, log in, and read the caller. Route: <c>api/auth</c>. Only <c>me</c> needs a token.</summary>
public sealed class AuthController(
    ICommandHandler<RegisterUserCommand, UserResponse> register,
    ICommandHandler<LoginCommand, LoginResponse> login,
    IQueryHandler<GetCurrentUserQuery, UserResponse> getCurrentUser) : ApiControllerBase
{
    /// <summary>Creates a Customer: 201, or 409 <c>EMAIL_TAKEN</c>.</summary>
    [HttpPost("register")]
    [ProducesResponseType<UserResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken ct)
    {
        var result = await register.HandleAsync(new RegisterUserCommand(request.Email, request.Password), ct);
        return FromResult(result, user => StatusCode(StatusCodes.Status201Created, user));
    }

    /// <summary>Issues an access token: 200, or 401 <c>INVALID_CREDENTIALS</c>.</summary>
    [HttpPost("login")]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
    {
        var result = await login.HandleAsync(new LoginCommand(request.Email, request.Password), ct);
        return FromResult(result, Ok);
    }

    /// <summary>Returns the caller with the role they have now.</summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var result = await getCurrentUser.HandleAsync(new GetCurrentUserQuery(), ct);
        return FromResult(result, Ok);
    }
}
