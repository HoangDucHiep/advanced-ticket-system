using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using TicketSystem.IdentityAccess.Contracts;
using TicketSystem.Shared.Abstractions.Application;

namespace TicketSystem.IdentityAccess.Auth;

internal static class AuthRegistration
{
    /// <summary>Registers <see cref="ICurrentUser"/>, the role handler and one policy per role.</summary>
    public static IServiceCollection AddAuth(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddScoped<IAuthorizationHandler, RoleAuthorizationHandler>();
        services.TryAddSingleton<IUserRoleProvider, UnavailableUserRoleProvider>();

        var authorization = services.AddAuthorizationBuilder();
        foreach (var role in Roles.All)
        {
            authorization.AddPolicy(role, policy => policy
                .RequireAuthenticatedUser()
                .AddRequirements(new RoleRequirement(role)));
        }

        return services;
    }
}
