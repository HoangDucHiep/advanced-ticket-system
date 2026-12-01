using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using TicketSystem.IdentityAccess.Contracts;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Infrastructure.Web;

namespace TicketSystem.IntegrationTests.Auth;

/// <summary>
/// Test-only controller, loaded through <c>AddApplicationPart</c> by <see cref="AuthFactory"/>. It looks like a
/// module controller: it only attaches policies by name and reads <see cref="ICurrentUser"/>. Route: <c>api/AuthProbe/...</c>.
/// </summary>
[Authorize]
public sealed class AuthProbeController(ICurrentUser currentUser) : ApiControllerBase
{
    [HttpGet("admin-only")]
    [Authorize(Policy = Roles.Administrator)]
    public IActionResult AdminOnly() => Ok();

    [HttpGet("customer-only")]
    [Authorize(Policy = Roles.Customer)]
    public IActionResult CustomerOnly() => Ok();

    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct) =>
        Ok(new MeResponse(currentUser.IsAuthenticated, currentUser.UserId, await currentUser.GetRoleAsync(ct)));

    [HttpGet("anonymous")]
    [AllowAnonymous]
    public IActionResult Anonymous() => Ok(new MeResponse(currentUser.IsAuthenticated, currentUser.UserId, null));
}

/// <summary>
/// No authorization attribute of any kind: the shape of a public endpoint such as the future login. It must stay
/// public; a fallback policy (authenticate everything by default) would turn it into a 401.
/// </summary>
public sealed class PublicProbeController : ApiControllerBase
{
    [HttpGet("open")]
    public IActionResult Open() => Ok();
}

public sealed record MeResponse(bool IsAuthenticated, Guid? UserId, string? Role);
