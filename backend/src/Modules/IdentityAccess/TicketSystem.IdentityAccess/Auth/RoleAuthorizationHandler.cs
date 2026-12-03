using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

using TicketSystem.Shared.Abstractions.Application;

namespace TicketSystem.IdentityAccess.Auth;

/// <summary>
/// Succeeds when the caller's current role (from <see cref="ICurrentUser"/>, not the token) is one of the required ones.
/// Registered as scoped so it can take the scoped <see cref="ICurrentUser"/> directly; the authorization service
/// resolves handlers from the request scope.
/// </summary>
internal sealed class RoleAuthorizationHandler(ICurrentUser currentUser, IHttpContextAccessor accessor)
    : AuthorizationHandler<RoleRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, RoleRequirement requirement)
    {
        var ct = accessor.HttpContext?.RequestAborted ?? CancellationToken.None;

        if (await currentUser.GetRoleAsync(ct) is { } role && requirement.Roles.Contains(role))
        {
            context.Succeed(requirement);
        }
    }
}
