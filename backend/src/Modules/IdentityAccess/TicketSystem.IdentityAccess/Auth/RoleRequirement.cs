using Microsoft.AspNetCore.Authorization;

namespace TicketSystem.IdentityAccess.Auth;

/// <summary>Requires the caller's current role to equal <paramref name="Role"/>.</summary>
internal sealed record RoleRequirement(string Role) : IAuthorizationRequirement;
