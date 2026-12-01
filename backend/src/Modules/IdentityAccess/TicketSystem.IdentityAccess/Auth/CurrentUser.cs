using Microsoft.AspNetCore.Http;

using TicketSystem.IdentityAccess.Contracts;
using TicketSystem.Shared.Abstractions.Application;

namespace TicketSystem.IdentityAccess.Auth;

/// <summary>
/// The caller of the current request. The id comes from the token's <c>sub</c> claim; the role is asked from
/// <see cref="IUserRoleProvider"/> once per request and never read from any claim.
/// </summary>
internal sealed class CurrentUser(IHttpContextAccessor accessor, IUserRoleProvider roles) : ICurrentUser
{
    private bool _roleLoaded;
    private string? _role;

    public bool IsAuthenticated => accessor.HttpContext?.User.Identity?.IsAuthenticated ?? false;

    public Guid? UserId =>
        Guid.TryParse(accessor.HttpContext?.User.FindFirst("sub")?.Value, out var id) ? id : null;

    public async Task<string?> GetRoleAsync(CancellationToken ct)
    {
        if (_roleLoaded)
        {
            return _role;
        }

        if (UserId is { } userId)
        {
            _role = await roles.GetCurrentRoleAsync(userId, ct);
        }

        _roleLoaded = true; // scoped service: this is one request
        return _role;
    }
}
