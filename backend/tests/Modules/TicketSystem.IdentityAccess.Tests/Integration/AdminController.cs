using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using TicketSystem.IdentityAccess.Contracts;
using TicketSystem.Shared.Infrastructure.Web;

namespace TicketSystem.IdentityAccess.Tests.Integration;

/// <summary>
/// Test-only stand-in for the future <c>/api/admin/...</c> endpoints, loaded through <c>WithApplicationPart</c>. It only
/// attaches the <c>Administrator</c> policy by name, the way every real admin controller will. Route: <c>api/admin/probe</c>.
/// </summary>
public sealed class AdminController : ApiControllerBase
{
    /// <summary>Succeeds only for an Administrator.</summary>
    [HttpGet("probe")]
    [Authorize(Policy = Roles.Administrator)]
    public IActionResult Probe() => Ok();
}
