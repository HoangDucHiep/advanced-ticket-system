using Microsoft.AspNetCore.Authorization;

namespace TicketSystem.IdentityAccess.Auth;

/// <summary>Requires the caller's current role to be one of <paramref name="Roles"/>.</summary>
internal sealed record RoleRequirement(params string[] Roles) : IAuthorizationRequirement;
